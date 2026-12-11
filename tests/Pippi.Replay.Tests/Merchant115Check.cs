using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Merchant;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Map;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;
using PippiCharacter = Pippi.PippiCode.Character.Pippi;

public static partial class ReplayCheck
{
    private static async Task VerifyMerchant115(Player player)
    {
        var manager = RunManager.Instance;
        await manager.EnterRoomDebug(RoomType.Shop, MapPointType.Shop, null, false);
        var synchronizer = manager.MerchantSynchronizer;
        var inventory = synchronizer.GetInventoryFor(player);
        var entry = inventory.AllEntries.OfType<MerchantCardEntry>().First(e => e.IsStocked);
        var wallet = typeof(PippiCharacter).Assembly.GetType("Pippi.PippiCode.Progression.PpWallet")!;
        AccessTools.Method(wallet, "Grant").Invoke(null, [player, 3000]);
        int Pp() => (int)AccessTools.Method(wallet,"Balance").Invoke(null, [player])!;
        int originalPp = Pp(), gold = player.Gold, price = entry.Cost;
        var leaving = AccessTools.Field(synchronizer.GetType(), "_isLocalPlayerLeaving");
        leaving.SetValue(synchronizer, true);
        try { Check("Reject PP purchase after choosing to leave", await synchronizer.PurchaseLocalEntry(entry) ? 1 : 0, 0); }
        finally { leaving.SetValue(synchronizer, false); }
        Check("Declined purchase leaves PP unchanged", Pp(), originalPp);
        Check("Declined purchase leaves stock unchanged", entry.IsStocked ? 1 : 0, 1);
        Check("Native merchant entry can be bought with PP", await synchronizer.PurchaseLocalEntry(entry) ? 1 : 0, 1);
        Check("Native merchant purchase charges PP exactly once", Pp(), originalPp - 3 * price);
        Check("PP-only purchase does not spend gold", player.Gold, gold);
        Check("Purchased entry cleared from stock", entry.IsStocked ? 1 : 0, 0);
    }
}