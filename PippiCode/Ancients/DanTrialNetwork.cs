using System.Runtime.CompilerServices;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Multiplayer;
using MegaCrit.Sts2.Core.Multiplayer.Game;
using MegaCrit.Sts2.Core.Multiplayer.Messages.Game;
using MegaCrit.Sts2.Core.Multiplayer.Serialization;
using MegaCrit.Sts2.Core.Multiplayer.Transport;
using MegaCrit.Sts2.Core.Nodes.Screens;
using MegaCrit.Sts2.Core.Nodes.Screens.Overlays;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;

namespace Pippi.PippiCode.Ancients;

// Reward choices can still be consuming per-player choice IDs on other
// machines. Address this vote by room instead, with one decision from the host.
internal sealed class DanTrialMessage : INetMessage, IRunLocationTargetedMessage
{
    public RunLocation Location { get; set; }
    internal bool IsDecision;
    internal bool Accepted;
    public bool ShouldBroadcast => false;
    public bool ShouldBuffer => true;
    public NetTransferMode Mode => NetTransferMode.Reliable;
    public LogLevel LogLevel => LogLevel.VeryDebug;

    public void Serialize(PacketWriter writer)
    {
        writer.Write(Location);
        writer.WriteBool(IsDecision);
        writer.WriteBool(Accepted);
    }

    public void Deserialize(PacketReader reader)
    {
        Location = reader.Read<RunLocation>();
        IsDecision = reader.ReadBool();
        Accepted = reader.ReadBool();
    }
}

internal sealed class DanTrialBallot(IEnumerable<ulong> players)
{
    private readonly HashSet<ulong> _players = [..players];
    private readonly Dictionary<ulong,bool> _votes = new();
    private readonly TaskCompletionSource<bool> _result = new(TaskCreationOptions.RunContinuationsAsynchronously);
    internal Task<bool> Result => _result.Task;
    internal void Finish(bool accepted) => _result.TrySetResult(accepted);

    internal void Record(ulong sender, bool accepted)
    {
        if (!Result.IsCompleted && _players.Contains(sender)) _votes.TryAdd(sender,accepted);
    }

    internal void Withdraw(ulong sender) => _votes.Remove(sender);

    // Wait for everyone still here. A missing player can't consent to a fight.
    internal bool? Decide(IEnumerable<ulong> online)
    {
        if (Result.IsCompleted) return null;
        var present = online.ToHashSet();
        if (_players.Any(id => present.Contains(id) && !_votes.ContainsKey(id))) return null;
        return _players.All(id => present.Contains(id) && _votes.GetValueOrDefault(id));
    }
}

internal static class DanTrialNetwork
{
    // A peer can finish their rewards before the host opens the question.
    private static readonly ConditionalWeakTable<CombatRoom,DanTrialBallot> Ballots = new();
    private static DanTrialBallot For(RunState run, CombatRoom room) =>
        Ballots.GetValue(room,_ => new DanTrialBallot(run.Players.Select(p => p.NetId)));

    [HarmonyPatch(typeof(RewardsSetSynchronizer), MethodType.Constructor,
        [typeof(RunLocationTargetedMessageBuffer),typeof(INetGameService),typeof(IPlayerCollection),typeof(ulong)])]
    private static class Register
    {
        private static void Postfix(RunLocationTargetedMessageBuffer messageBuffer) =>
            messageBuffer.RegisterMessageHandler<DanTrialMessage>(Receive);
    }

    [HarmonyPatch(typeof(RewardsSetSynchronizer), nameof(RewardsSetSynchronizer.Dispose))]
    private static class Unregister
    {
        private static void Prefix(RunLocationTargetedMessageBuffer ____messageBuffer) =>
            ____messageBuffer.UnregisterMessageHandler<DanTrialMessage>(Receive);
    }

    private static void Receive(DanTrialMessage message, ulong sender)
    {
        var manager = RunManager.Instance;
        if (manager.DebugOnlyGetState() is not { CurrentRoomCount: 1,
            CurrentRoom: CombatRoom { RoomType: RoomType.Elite } room } run ||
            message.Location != run.RunLocation || !manager.NetService.IsConnected) return;
        if (manager.NetService.Type == NetGameType.Host && !message.IsDecision && sender != manager.NetService.NetId)
        {
            if (manager.RunLobby?.PlayerIds.Contains(sender) != true) return;
            var ballot = For(run,room);
            // A rejoining player may still be on the original reward screen.
            if (ballot.Result.IsCompletedSuccessfully)
            {
                manager.NetService.SendMessage(new DanTrialMessage
                    { Location=run.RunLocation, IsDecision=true, Accepted=ballot.Result.Result },sender);
                return;
            }
            ballot.Record(sender,message.Accepted);
            Publish(manager,run,ballot);
        }
        else if (manager.NetService is NetClientGameService client && message.IsDecision && sender == client.HostNetId)
            For(run,room).Finish(message.Accepted);
    }

    private static void Publish(RunManager manager, RunState run, DanTrialBallot ballot)
    {
        if (manager.RunLobby is not { } lobby || ballot.Decide(lobby.PlayerIds) is not { } result) return;
        manager.NetService.SendMessage(new DanTrialMessage { Location=run.RunLocation, IsDecision=true, Accepted=result });
        ballot.Finish(result);
    }

    internal static async Task<bool> Vote(RunManager manager, RunState run, CombatRoom room, bool accepted)
    {
        var ballot = For(run,room);
        var lobby = manager.RunLobby!;
        var net = manager.NetService;
        var waiting = (NOverlayStack.Instance?.Peek() as NRewardsScreen)?.GetNodeOrNull<Control>("%WaitingForOtherPlayers");
        void Disconnected() => ballot.Finish(false);
        void PlayerLeft(ulong id)
        {
            if (net.Type == NetGameType.Host && net.IsConnected && run.CurrentRoom == room)
            {
                ballot.Withdraw(id);
                Publish(manager,run,ballot);
            }
        }
        lobby.LocalPlayerDisconnected += Disconnected;
        lobby.RemotePlayerDisconnected += PlayerLeft;
        try
        {
            waiting?.Show();
            if (net.Type == NetGameType.Host)
            {
                ballot.Record(net.NetId,accepted);
                Publish(manager,run,ballot);
            }
            else net.SendMessage(new DanTrialMessage { Location=run.RunLocation, Accepted=accepted });
            return await ballot.Result;
        }
        finally
        {
            lobby.LocalPlayerDisconnected -= Disconnected;
            lobby.RemotePlayerDisconnected -= PlayerLeft;
            if (GodotObject.IsInstanceValid(waiting)) waiting.Hide();
        }
    }
}
