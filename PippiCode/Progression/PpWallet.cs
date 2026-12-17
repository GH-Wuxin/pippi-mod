using MegaCrit.Sts2.Core.Rooms;
using BaseLib.Utils;
using MegaCrit.Sts2.Core.Entities.Players;
using Pippi.PippiCode.Cards;
using Pippi.PippiCode.Ancients;

namespace Pippi.PippiCode.Progression;

internal static class PpWallet
{
    public const string IconPath = MainFile.ResPath + "/images/ui/pp.tres";
    private static readonly SavedSpireField<Player, int> SavedBalance = new(() => 0, "BalancePp");
    private static readonly SavedSpireField<Player, int> ShopRefundCap = new(() => 0, "SupporterRefund");
    private static readonly SavedSpireField<Player, int> RestCoupon = new(() => 0, "CampOvertimeDiscount");
    private static readonly SavedSpireField<Player, int> ZenithContracts = new(() => 0, "BlueZenithContracts");
    private static readonly SavedSpireField<Player, int> UpgradedZenithContracts = new(() => 0, "BlueZenithUpgradedContracts");
    private static readonly SpireField<Player, string> LastResult = new(() => "");

    public static event Action<Player>? Changed;

    public static void Initialize()
    {
        // Register the field before the game builds its save schema.
        _ = SavedBalance.Name;
        _ = ShopRefundCap.Name;
        _ = RestCoupon.Name;
        _ = ZenithContracts.Name;
        _ = UpgradedZenithContracts.Name;
    }

    internal static int EventPrice(Player player, int price) => Character.LightMode.For(player)
        ? (int)Math.Min(int.MaxValue, ((long)price * 3 + 19) / 20 * 5) : price;

    public static int Balance(Player player) => SavedBalance[player];
    internal static int BlueZenithCount(Player player) => Character.LightMode.For(player) ? Math.Min(1, ZenithContracts[player]) : ZenithContracts[player];

    internal static void ActivateBlueZenith(Player player)
    {
        if (Character.LightMode.For(player) && ZenithContracts[player] > 0) return;
        ZenithContracts[player]++;
        Changed?.Invoke(player);
    }

    internal static (int Normal, int Elite, int Boss) ZenithPayout(Player player)
    {
        int total = BlueZenithCount(player);
        return Character.LightMode.For(player) ? (total * 7, total * 27, total * 72)
            : (total * BlueZenith.NormalPp, total * BlueZenith.ElitePp, total * BlueZenith.BossPp);
    }

    internal static int ZenithVictoryPp(Player player, RoomType room)
    {
        if (Character.LightMode.For(player) && ZenithContracts[player] > 0)
        {
            return player.RunState.Rng.CombatCardGeneration.NextInt(3) switch { 0 => 7, 1 => 27, _ => 72 };
        }
        var payout = ZenithPayout(player);
        return room switch
        {
            RoomType.Monster => payout.Normal,
            RoomType.Elite => payout.Elite,
            RoomType.Boss => payout.Boss,
            _ => 0
        };
    }

    public static string Result(Player player) => LastResult[player] ?? "";

    public static int ShopRefund(Player player) => ShopRefundCap[player];
    public static int RestDiscount(Player player) => RestCoupon[player];

    public static void BankCoupons(Player player, int shopCap, int restAmount)
    {
        ShopRefundCap[player] = Math.Max(ShopRefundCap[player], shopCap);
        RestCoupon[player] = Math.Max(RestCoupon[player], restAmount);
    }

    public static int RedeemShopRefund(Player player, int spentPp)
    {
        int refund = Math.Min(ShopRefundCap[player], spentPp / 2);
        if (refund > 0)
        {
            ShopRefundCap[player] = 0;
            Refund(player, refund);
        }
        return refund;
    }

    public static int TakeRestDiscount(Player player)
    {
        int amount = RestCoupon[player];
        RestCoupon[player] = 0;
        return amount;
    }

    public static void Award(Player player, PpResult result)
    {
        int amount = EarnedAmount(player, result.Points);
        SavedBalance[player] += amount;
        LastResult[player] = $"{result.Grade}  +{amount} pp";
        Changed?.Invoke(player);
    }

    internal static int EarnedAmount(Player player, int amount) =>
        Character.LightMode.For(player) && !LightHandLimit.Enabled(player) && player.GetRelic<TwinSticks>() is not null
            ? (int)((long)amount * 7 / 10) : amount;

    internal static void Grant(Player player, int amount) => Refund(player, EarnedAmount(player, amount));

    public static bool TrySpend(Player player, int amount)
    {
        if (amount < 0 || Balance(player) < amount)
            return false;

        if (amount > 0)
        {
            SavedBalance[player] -= amount;
            Changed?.Invoke(player);
        }
        return true;
    }

    internal static bool TrySpendTogether(IReadOnlyList<Player> players, int amount)
    {
        if (amount < 0 || players.Any(player => Balance(player) < amount))
            return false;
        if (amount == 0)
            return true;

        foreach (var player in players)
            SavedBalance[player] -= amount;
        foreach (var player in players)
            Changed?.Invoke(player);
        return true;
    }

    public static void Refund(Player player, int amount)
    {
        if (amount > 0)
        {
            SavedBalance[player] += amount;
            Changed?.Invoke(player);
        }
    }
}
