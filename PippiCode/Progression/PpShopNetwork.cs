using BaseLib.Utils;
using HarmonyLib;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Merchant;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Multiplayer.Game;
using MegaCrit.Sts2.Core.Multiplayer.Game.Lobby;
using MegaCrit.Sts2.Core.Multiplayer.Messages.Game;
using MegaCrit.Sts2.Core.Multiplayer.Serialization;
using MegaCrit.Sts2.Core.Multiplayer.Transport;
using MegaCrit.Sts2.Core.Runs;
using PippiCharacter = Pippi.PippiCode.Character.Pippi;

namespace Pippi.PippiCode.Progression;

// Exactly one purchase message per accepted click, even for card removal (which can be cancelled later).
internal sealed class PpShopPaymentMessage : INetMessage, IRunLocationTargetedMessage
{
    public RunLocation Location { get; set; }
    public int Preferences { get; set; }
    public uint? EntryId { get; set; }
    public int Gold { get; set; }
    public int Pp { get; set; }
    public bool ShouldBroadcast => true;
    public bool ShouldBuffer => true;
    public NetTransferMode Mode => NetTransferMode.Reliable;
    public LogLevel LogLevel => LogLevel.VeryDebug;

    public void Serialize(PacketWriter writer)
    {
        writer.Write(Location);
        writer.WriteUInt((uint)Preferences, 2);
        writer.WriteBool(EntryId.HasValue);
        if (EntryId is { } id)
        {
            writer.WriteUInt(id, 8); // The native merchant inventory also uses an 8-bit entry ID.
            writer.WriteInt(Gold);
            writer.WriteInt(Pp);
        }
    }

    public void Deserialize(PacketReader reader)
    {
        Location = reader.Read<RunLocation>();
        Preferences = (int)reader.ReadUInt(2);
        EntryId = reader.ReadBool() ? reader.ReadUInt(8) : null;
        if (EntryId.HasValue)
        {
            Gold = reader.ReadInt();
            Pp = reader.ReadInt();
        }
    }
}

internal static class PpShopNetwork
{
    private static readonly AccessTools.FieldRef<MerchantSynchronizer, List<MerchantInventory>> Inventories =
        AccessTools.FieldRefAccess<MerchantSynchronizer, List<MerchantInventory>>("_inventories");
    private static readonly SpireField<MerchantInventory, Task> RemotePurchases = new(() => Task.CompletedTask);

    internal static void SendPreferences(Player player, int preferences)
    {
        var manager = RunManager.Instance;
        if (manager.NetService is { Type: NetGameType.Host or NetGameType.Client } net && net.NetId == player.NetId)
            net.SendMessage(new PpShopPaymentMessage { Location = manager.RunLocationTargetedBuffer.CurrentLocation, Preferences = preferences });
    }

    [HarmonyPatch(typeof(MerchantSynchronizer), MethodType.Constructor,
        [typeof(INetGameService), typeof(IRunState), typeof(RunLocationTargetedMessageBuffer),
            typeof(MapSelectionSynchronizer), typeof(RunLobby)])]
    private static class Register
    {
        private static void Postfix(RunLocationTargetedMessageBuffer locationBuffer) =>
            locationBuffer.RegisterMessageHandler<PpShopPaymentMessage>(Receive);
    }

    [HarmonyPatch(typeof(MerchantSynchronizer), nameof(MerchantSynchronizer.Dispose))]
    private static class Unregister
    {
        private static void Prefix(RunLocationTargetedMessageBuffer ____locationBuffer) =>
            ____locationBuffer.UnregisterMessageHandler<PpShopPaymentMessage>(Receive);
    }

    [HarmonyPatch(typeof(MerchantSynchronizer), nameof(MerchantSynchronizer.PurchaseLocalEntry))]
    private static class LocalPurchase
    {
        [HarmonyBefore("Adnermo.STS2_Things")]
        private static bool Prefix(MerchantSynchronizer __instance, MerchantEntry entry, bool ____isLocalPlayerLeaving, MapSelectionSynchronizer ____mapSelectionSynchronizer, ref Task<bool> __result)
        {
            // A real PP purchase wins. If PP cannot cover the quote, leave the normal
            // path (including Things' opt-in bargaining) intact.
            if (!PpMerchant.Supports(entry) || (entry.IsStocked &&
                !PpMerchant.Quote(entry.Player, entry.Cost).Affordable))
                return true;

            __result = Buy(__instance, entry, ____isLocalPlayerLeaving, ____mapSelectionSynchronizer);
            return false;
        }
    }

    private static async Task<bool> Buy(MerchantSynchronizer synchronizer, MerchantEntry entry,
        bool isLocalPlayerLeaving, MapSelectionSynchronizer map)
    {
        var player = entry.Player;
        if (!LocalContext.IsMe(player) || entry.Id is not { } id)
            throw new InvalidOperationException("Pippi checkout requires a local, registered merchant entry.");

        // Match the native 0.115 checkout barrier before entering the inventory.
        if (isLocalPlayerLeaving)
            return false;
        var inventory = synchronizer.GetInventoryFor(player);
        if (!inventory.TryBeginPurchase())
            return false;
        try
        {
            if (!entry.IsStocked)
            {
                entry.InvokePurchaseFailed(PurchaseStatus.FailureOutOfStock);
                return false;
            }
            var quote = PpMerchant.Quote(player, entry.Cost);
            if (!quote.Affordable || !entry.EnoughGold)
            {
                entry.InvokePurchaseFailed(PurchaseStatus.FailureGold);
                return false;
            }
            using var voteHold = await map.HoldLocalVote();
            if (voteHold is null)
                return false;

            // Preserve the native attempt-before-resolution order. Card removal, and
            // third-party acquisition hooks, can require synchronized player choices.
            var manager = RunManager.Instance;
            if (manager.NetService.Type is NetGameType.Host or NetGameType.Client)
            {
                manager.NetService.SendMessage(new PpShopPaymentMessage
                {
                    Location = manager.RunLocationTargetedBuffer.CurrentLocation,
                    Preferences = PpMerchant.PaymentPreferences(player),
                    EntryId = id,
                    Gold = quote.Gold,
                    Pp = quote.Pp
                });
            }
            return await PpMerchant.PurchaseWithQuote(inventory, entry, quote);
        }
        finally
        {
            inventory.EndPurchase();
        }
    }

    private static void Receive(PpShopPaymentMessage message, ulong senderId)
    {
        var manager = RunManager.Instance;
        var player = manager.DebugOnlyGetState()?.GetPlayer(senderId);
        if (player?.Character is not PippiCharacter || LocalContext.IsMe(player))
            return;

        PpMerchant.SetPreferences(player, message.Preferences);
        if (message.EntryId is not { } id)
            return;

        var synchronizer = manager.MerchantSynchronizer;
        if (GetActiveInventory(synchronizer, player) is not { } inventory)
            return;
        var previous = RemotePurchases[inventory]!;
        RemotePurchases[inventory] = TaskHelper.RunSafely(BuyRemote(previous, synchronizer, player, inventory,
            message.Location, id, new PpMerchant.Checkout(message.Gold, message.Pp, 0)));
    }

    private static MerchantInventory? GetActiveInventory(MerchantSynchronizer synchronizer, Player player)
    {
        // The 0.115 synchronizer clears its inventories when the party leaves.
        // Match vanilla's late-packet handling instead of indexing a cleared list.
        int index = player.RunState.GetPlayerSlotIndex(player);
        var inventories = Inventories(synchronizer);
        return (uint)index < (uint)inventories.Count ? inventories[index] : null;
    }

    private static async Task BuyRemote(Task previous, MerchantSynchronizer synchronizer, Player player,
        MerchantInventory inventory, RunLocation location, uint id, PpMerchant.Checkout quote)
    {
        // An earlier removal may still be waiting for its choice on this peer.
        if (!previous.IsCompleted)
            await Task.WhenAny(previous);
        var manager = RunManager.Instance;
        if (!Equals(manager.RunLocationTargetedBuffer.CurrentLocation, location) ||
            !ReferenceEquals(manager.MerchantSynchronizer, synchronizer) ||
            !ReferenceEquals(GetActiveInventory(synchronizer, player), inventory))
            return;
        var entry = inventory.AllEntries.FirstOrDefault(e => e.Id == id);
        if (entry == null || !PpMerchant.Supports(entry) || !entry.IsStocked ||
            !PpMerchant.MatchesPrice(entry.Player, quote, entry.Cost) || !PpMerchant.CanPay(entry.Player, quote))
            throw new InvalidOperationException($"Pippi checkout for merchant entry {id} disagrees with local stock, payment bindings, price or balances.");

        // Like vanilla, both peers must enter the attempt before its asynchronous card
        // choice or acquisition hooks can resolve. A false result is a normal cancel or
        // capacity failure; it has not settled the quoted payment.
        if (!await PpMerchant.PurchaseWithQuote(inventory, entry, quote))
            MainFile.Logger.Info($"Pippi merchant entry {id} returned unsuccessful on this peer.");
    }
}

