using System.Runtime.CompilerServices;
using System.Collections.Concurrent;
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
    // Affordability, the wire path and settlement must agree on the actual patched body.
    private static readonly ConcurrentDictionary<Type, bool> PaymentBindings = new();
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
        && entry.Player.Character is PippiCharacter
        && PaymentBindings.TryGetValue(entry.GetType(), out bool bound) && bound;

    public static Checkout Quote(Player player, int price) =>
        Quote(player, price, UsesPp(player), PrefersGold(player));

    internal static Checkout Quote(Player player, int price, bool usePp, bool preferGold)
    {
        int rate = Rate(player);
        int ppCapacity = usePp ? PpWallet.Balance(player) / rate : 0;
        int eligibleForPp = preferGold ? Math.Max(0, price - player.Gold) : price;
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

    internal static bool CanPay(Player player, Checkout quote) =>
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
            foreach (var entry in entries)
            {
                var purchase = AccessTools.DeclaredMethod(entry, "OnTryPurchaseInternal");
                if (purchase?.GetCustomAttribute<AsyncStateMachineAttribute>() != null && AccessTools.AsyncMoveNext(purchase) is { } move)
                    yield return move;
                else
                    MainFile.Logger.Warn($"PP shop: {entry.Name} has no supported purchase body; this item uses native payment.");
            }
        }

        [HarmonyPriority(Priority.Last)]
        private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions,
            MethodBase __originalMethod)
        {
            var code = instructions.ToList();
            var native = AccessTools.DeclaredMethod(typeof(PlayerCmd), nameof(PlayerCmd.LoseGold),
                [typeof(decimal), typeof(Player), typeof(GoldLossType)]);
            var pay = AccessTools.DeclaredMethod(typeof(PpMerchant), nameof(Pay));
            var state = __originalMethod.DeclaringType!;
            var owner = AccessTools.DeclaredField(state, "<>4__this");
            var type = state.DeclaringType!;
            var calls = native == null ? [] : code.Select((op, index) => (op, index))
                .Where(x => x.op.Calls(native)).Select(x => x.index).ToArray();
            bool bound = calls.Length == 1 && owner?.FieldType == type && pay != null &&
                code[calls[0]].blocks.Count == 0;
            PaymentBindings[type] = bound;
            if (!bound)
            {
                MainFile.Logger.Warn($"PP shop: {type.Name} expected a single compatible payment, found {calls.Length}; this item uses native payment.");
                return code;
            }

            int at = calls[0];
            var loadState = new CodeInstruction(OpCodes.Ldarg_0);
            code[at].MoveLabelsTo(loadState);
            code[at].opcode = OpCodes.Call;
            code[at].operand = pay;
            code.Insert(at, loadState);
            code.Insert(at + 1, new CodeInstruction(OpCodes.Ldfld, owner));
            return code;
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
