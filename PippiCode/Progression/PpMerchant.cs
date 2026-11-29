using System.Reflection;
using System.Reflection.Emit;
using BaseLib.Utils;
using HarmonyLib;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Gold;
using MegaCrit.Sts2.Core.Entities.Merchant;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Hooks;
using PippiCharacter = Pippi.PippiCode.Character.Pippi;

namespace Pippi.PippiCode.Progression;

internal static class PpMerchant
{
    private static int Rate(Player player) => Character.LightMode.For(player) ? 3 : 2;
    private const int PpDisabled = 1;
    private const int GoldFirst = 2;

    private static readonly SavedSpireField<Player, int> Preferences = new(() => 0, "PpMerchantPreferences");
    private static readonly SpireField<MerchantEntry, Checkout?> Receipts = new(() => null);
    private static readonly SpireField<MerchantEntry, Checkout?> AcceptedQuotes = new(() => null);

    public static event Action<Player>? PreferencesChanged;
    public static event Action<Player, Checkout>? Paid;

    internal readonly record struct Checkout(int Gold, int Pp, int MissingGold)
    {
        public bool Affordable => MissingGold == 0;
        public int RefundPp { get; init; }
    }

    public static void Initialize() => _ = Preferences.Name;

    public static bool UsesPp(Player player) => (Preferences[player] & PpDisabled) == 0;

    public static bool PrefersGold(Player player) => (Preferences[player] & GoldFirst) != 0;

    public static void TogglePp(Player player)
    {
        ChangePreferences(player, Preferences[player] ^ PpDisabled);
    }

    public static void TogglePriority(Player player)
    {
        ChangePreferences(player, Preferences[player] ^ GoldFirst);
    }

    internal static int PaymentPreferences(Player player) => Preferences[player];

    private static void ChangePreferences(Player player, int value)
    {
        SetPreferences(player, value);
        PpShopNetwork.SendPreferences(player, value);
    }

    internal static void SetPreferences(Player player, int value)
    {
        if (Preferences[player] == value)
            return;
        Preferences[player] = value;
        PreferencesChanged?.Invoke(player);
    }

    public static bool Supports(MerchantEntry? entry) =>
        entry is (MerchantCardEntry or MerchantPotionEntry or MerchantRelicEntry or MerchantCardRemovalEntry)
        && entry.Player.Character is PippiCharacter;

    public static Checkout Quote(Player player, int price)
    {
        int rate = Rate(player);
        int ppCapacity = UsesPp(player) ? PpWallet.Balance(player) / rate : 0;
        int eligibleForPp = PrefersGold(player) ? Math.Max(0, price - player.Gold) : price;
        int ppCovered = Math.Min(eligibleForPp, ppCapacity);
        int gold = price - ppCovered;
        return new Checkout(gold, ppCovered * rate, Math.Max(0, gold - player.Gold));
    }

    internal static async Task<bool> PurchaseWithQuote(MerchantInventory inventory, MerchantEntry entry, Checkout quote)
    {
        AcceptedQuotes[entry] = quote;
        try
        {
            return await inventory.TryPurchaseEntryWithIdUnsynchronized(entry.Id!.Value);
        }
        finally
        {
            AcceptedQuotes[entry] = null;
            Receipts[entry] = null;
        }
    }

    internal static bool MatchesPrice(Player player, Checkout quote, int price) => quote.Gold >= 0 && quote.Pp >= 0
        && quote.Pp % Rate(player) == 0 && (long)quote.Gold + quote.Pp / Rate(player) == price;

    private static bool CanPay(Player player, Checkout quote) =>
        quote.Affordable && player.Gold >= quote.Gold && PpWallet.Balance(player) >= quote.Pp;

    [HarmonyPatch(typeof(MerchantEntry), nameof(MerchantEntry.EnoughGold), MethodType.Getter)]
    private static class Affordability
    {
        private static void Postfix(MerchantEntry __instance, ref bool __result)
        {
            if (Supports(__instance))
                __result = CanPay(__instance.Player, AcceptedQuotes[__instance] ?? Quote(__instance.Player, __instance.Cost));
        }
    }

    [HarmonyPatch]
    private static class Payment
    {
        private static IEnumerable<MethodBase> TargetMethods()
        {
            Type[] entries = [typeof(MerchantCardEntry), typeof(MerchantPotionEntry),
                typeof(MerchantRelicEntry), typeof(MerchantCardRemovalEntry)];
            foreach (Type entry in entries)
                yield return AccessTools.AsyncMoveNext(AccessTools.DeclaredMethod(entry, "OnTryPurchaseInternal"));
        }

        private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions,
            MethodBase __originalMethod)
        {
            var loseGold = AccessTools.Method(typeof(PlayerCmd), nameof(PlayerCmd.LoseGold));
            var pay = AccessTools.Method(typeof(PpMerchant), nameof(Pay));
            var entry = AccessTools.Field(__originalMethod.DeclaringType, "<>4__this");
            foreach (var instruction in instructions)
            {
                if (instruction.Calls(loseGold))
                {
                    var loadThis = new CodeInstruction(OpCodes.Ldarg_0);
                    instruction.MoveLabelsTo(loadThis);
                    yield return loadThis;
                    yield return new CodeInstruction(OpCodes.Ldfld, entry);
                    instruction.opcode = OpCodes.Call;
                    instruction.operand = pay;
                }
                yield return instruction;
            }
        }
    }

    private static async Task Pay(decimal price, Player player, GoldLossType lossType, MerchantEntry entry)
    {
        if (player.Character is not PippiCharacter)
        {
            await PlayerCmd.LoseGold(price, player, lossType);
            return;
        }

        var checkout = AcceptedQuotes[entry] ?? Quote(player, (int)price);
        if (!CanPay(player, checkout) || !PpWallet.TrySpend(player, checkout.Pp))
            throw new InvalidOperationException("The payment balance changed during checkout.");

        try
        {
            if (checkout.Gold > 0)
                await PlayerCmd.LoseGold(checkout.Gold, player, lossType);
        }
        catch
        {
            PpWallet.Refund(player, checkout.Pp);
            throw;
        }
        Receipts[entry] = checkout;
    }

    [HarmonyPatch(typeof(Hook), nameof(Hook.AfterItemPurchased))]
    private static class ReportPayment
    {
        [HarmonyPriority(Priority.First)]
        private static void Prefix(Player player, MerchantEntry itemPurchased, ref int goldSpent)
        {
            if (!Supports(itemPurchased) || Receipts[itemPurchased] is not { } checkout)
                return;

            Receipts[itemPurchased] = null;
            goldSpent = checkout.Gold;
            int refund = PpWallet.RedeemShopRefund(player, checkout.Pp);
            Paid?.Invoke(player, checkout with { RefundPp = refund });
        }
    }
}
