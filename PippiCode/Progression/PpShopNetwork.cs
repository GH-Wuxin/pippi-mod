using BaseLib.Utils;
using HarmonyLib;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Merchant;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Multiplayer.Game;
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
    private static readonly SpireField<MerchantInventory, Task> RemotePurchases = new(() => Task.CompletedTask);

    internal static void SendPreferences(Player player, int preferences)
    {
        var manager = RunManager.Instance;
        if (manager.NetService is { Type: NetGameType.Host or NetGameType.Client } net && net.NetId == player.NetId)
            net.SendMessage(new PpShopPaymentMessage { Location = manager.RunLocationTargetedBuffer.CurrentLocation, Preferences = preferences });
    }

    [HarmonyPatch(typeof(MerchantSynchronizer), MethodType.Constructor,
        [typeof(INetGameService), typeof(IRunState), typeof(RunLocationTargetedMessageBuffer)])]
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
        private static bool Prefix(MerchantSynchronizer __instance, MerchantEntry entry, ref Task<bool> __result)
        {
            if (!PpMerchant.Supports(entry))
                return true;

            __result = Buy(__instance, entry);
            return false;
        }
    }

    private static async Task<bool> Buy(MerchantSynchronizer synchronizer, MerchantEntry entry)
    {
        var player = entry.Player;
        if (!LocalContext.IsMe(player) || entry.Id is not { } id)
            throw new InvalidOperationException("Pippi checkout requires a local, registered merchant entry.");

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

        var inventory = manager.MerchantSynchronizer.GetInventoryFor(player);
        var previous = RemotePurchases[inventory]!;
        RemotePurchases[inventory] = TaskHelper.RunSafely(BuyRemote(previous, inventory, id,
            new PpMerchant.Checkout(message.Gold, message.Pp, 0)));
    }

    private static async Task BuyRemote(Task previous, MerchantInventory inventory, uint id, PpMerchant.Checkout quote)
    {
        // An earlier removal may still be waiting for its choice on this peer.
        if (!previous.IsCompleted)
            await Task.WhenAny(previous);
        var entry = inventory.AllEntries.FirstOrDefault(e => e.Id == id);
        if (entry == null || !PpMerchant.Supports(entry) || !PpMerchant.MatchesPrice(entry.Player, quote, entry.Cost))
            throw new InvalidOperationException($"Pippi checkout does not match merchant entry {id}.");

        await PpMerchant.PurchaseWithQuote(inventory, entry, quote);
    }
}

