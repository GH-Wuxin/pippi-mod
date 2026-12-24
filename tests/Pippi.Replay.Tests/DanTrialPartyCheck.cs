using Godot;
using FileAccess = System.IO.FileAccess;
using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Combat.History.Entries;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Multiplayer;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions;
using MegaCrit.Sts2.Core.Map;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Acts;
using MegaCrit.Sts2.Core.Models.Characters;
using MegaCrit.Sts2.Core.Models.Encounters;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.Multiplayer;
using MegaCrit.Sts2.Core.Multiplayer.Game;
using MegaCrit.Sts2.Core.Multiplayer.Transport;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using MegaCrit.Sts2.Core.Nodes.Multiplayer;
using MegaCrit.Sts2.Core.Nodes.Screens;
using MegaCrit.Sts2.Core.Nodes.Screens.Map;
using MegaCrit.Sts2.Core.Nodes.Screens.Overlays;
using MegaCrit.Sts2.Core.Platform;
using MegaCrit.Sts2.Core.Rewards;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.TestSupport;
using MegaCrit.Sts2.Core.Unlocks;
using Pippi.PippiCode.Ancients;
using Pippi.PippiCode.Character;
using Pippi.PippiCode.Monsters;
using PippiCharacter = Pippi.PippiCode.Character.Pippi;

public static partial class ReplayCheck
{
    // Run four isolated game processes. Replace only the wire, keeping the game's
    // message bus, lobby, reward stacks, room transitions and combat sync active.
    private sealed class TrialWire(string folder, ulong id)
    {
        private readonly Dictionary<ulong,long> _offset = new();
        private string Link(ulong from,ulong to) => Path.Combine(folder,$"{from}-{to}.bin");
        internal void Send(ulong to,byte[] bytes,int length,NetTransferMode mode,int channel)
        {
            using var file = new FileStream(Link(id,to),FileMode.Append,FileAccess.Write,FileShare.ReadWrite);
            using var w = new BinaryWriter(file);
            w.Write(length); w.Write((int)mode); w.Write(channel); w.Write(bytes,0,length);
        }

        internal void Pump(ulong from,INetHandler handler)
        {
            var path=Link(from,id);
            if (!File.Exists(path)) return;
            using var file = new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.ReadWrite);
            file.Position = _offset.GetValueOrDefault(from);
            using var r = new BinaryReader(file);
            while (file.Length-file.Position>=12)
            {
                var length=r.ReadInt32();
                var mode=(NetTransferMode)r.ReadInt32();
                var channel=r.ReadInt32();
                if (file.Length-file.Position<length) return;
                var bytes=r.ReadBytes(length);
                _offset[from]=file.Position;
                handler.OnPacketReceived(from,bytes,mode,channel);
            }
        }
    }

    private sealed class TrialHost(NetHostGameService service,TrialWire wire,int playerCount) : AbstractTestNetHost(service)
    {
        public override IEnumerable<ulong> ConnectedPeerIds => Enumerable.Range(2,playerCount-1).Select(n=>(ulong)n);
        public override ulong NetId => 1;
        public override bool IsConnected => true;
        public override Task<NetErrorInfo?> StartHost(int maxClients) => Task.FromResult<NetErrorInfo?>(null);
        public override void Update() { foreach (var peer in ConnectedPeerIds) wire.Pump(peer,service); }
        public override void SendMessageToClient(ulong peerId,byte[] bytes,int length,NetTransferMode mode,int channel=0)
            => wire.Send(peerId,bytes,length,mode,channel);
        public override void SendMessageToAll(byte[] bytes,int length,NetTransferMode mode,int channel=0)
        { foreach(var peer in ConnectedPeerIds) wire.Send(peer,bytes,length,mode,channel); }
        public override string? GetRawLobbyIdentifier() => null;
        public override void SetHostIsClosed(bool isClosed) {}
        public override void DisconnectClient(ulong peerId,NetError reason,bool now=false,string? debugReason=null)
            => ReportLine($"FAIL unexpected disconnect {peerId} {reason} {debugReason}");
        public override void StopHost(NetError reason,bool now=false) {}
    }

    private sealed class TrialClient(NetClientGameService service,TrialWire wire,ulong id) : NetClient(service)
    {
        public override bool IsConnected => true;
        public override ulong NetId => id;
        public override ulong HostNetId => 1;
        public override void Update() => wire.Pump(HostNetId,service);
        public override void SendMessageToHost(byte[] bytes,int length,NetTransferMode mode,int channel=0)
            => wire.Send(HostNetId,bytes,length,mode,channel);
        public override string? GetRawLobbyIdentifier() => null;
        public override void DisconnectFromHost(NetError reason,bool now=false)
            => ReportLine($"FAIL unexpected client disconnect {reason}");
    }

    private static async Task CheckParty(NGame game, string scenario, int playerCount)
    {
        var folder=System.Environment.GetEnvironmentVariable("PIPPI_PARTY_DIR")!;
        ulong id=ulong.Parse(System.Environment.GetEnvironmentVariable("PIPPI_PARTY_SEAT")!);
        var tree=(SceneTree)Engine.GetMainLoop();
        foreach (var key in new[]{"obtain_relic_ftue","combat_reward_ftue","map_select_ftue"})
            MegaCrit.Sts2.Core.Saves.SaveManager.Instance.Progress.MarkFtueAsComplete(key);
        var wire=new TrialWire(folder,id);
        var version=PeerVersionInfo.LocalDefault();
        INetGameService service;
        if (id==1)
        {
            var host=new NetHostGameService(version);
            var transport=new TrialHost(host,wire,playerCount);
            await host.StartTestHost(transport,playerCount);
            foreach (var peer in transport.ConnectedPeerIds)
            {
                host.HandshakeSucceeded(peer,version);
                host.SetPeerReadyForBroadcasting(peer);
            }
            service=host;
        }
        else
        {
            var client=new NetClientGameService(version);
            client.Initialize(new TrialClient(client,wire,id),PlatformType.None);
            client.HandshakeSucceeded(1,version);
            service=client;
        }
        var manager=RunManager.Instance;
        int ownerSeat=scenario=="trial"?3:playerCount;
        bool performers = scenario == "performer";
        bool standard = performers && System.Environment.GetEnvironmentVariable("PIPPI_REPLAY_SUITE")!.StartsWith("normal-");
        var players=Enumerable.Range(1,playerCount).Select(n=>n==ownerSeat || performers
            ? Player.CreateForNewRun<PippiCharacter>(UnlockState.all,(ulong)n)
            : Player.CreateForNewRun<Ironclad>(UnlockState.all,(ulong)n)).ToArray();
        var owner=players[ownerSeat-1];
        var run=RunState.CreateForNewRun(players,
            [ModelDb.Act<Overgrowth>().ToMutable(),ModelDb.Act<Hive>().ToMutable(),ModelDb.Act<Glory>().ToMutable()],
            standard ? [] : [ModelDb.Modifier<PippiLightRules>().ToMutable()],GameMode.Standard,false,0,"TRIALPARTY");
        var me=run.Players.Single(p=>p.NetId==id);
        manager.SetUpTest(run,service,disableCombatStateSync:false);
        manager.GenerateRooms();
        async Task Barrier(string phase,int? seats=null)
        {
            ReportLine($"SEAT {id} {phase} {run.RunLocation}");
            string Marker(int seat)=>Path.Combine(folder,$"{phase}-{seat}.ready");
            File.WriteAllText(Marker((int)id),"");
            await WaitFor(()=>Enumerable.Range(1,seats??playerCount).All(n=>File.Exists(Marker(n))),phase);
        }
        await Barrier("ready");
        tree.ProcessFrame+=service.Update;
        await (Task)AccessTools.Method(typeof(NGame),"StartRun").Invoke(game,[run])!;
        if(scenario!="trial")
        {
            try
            {
                if (performers) await CheckPerformerParty(run, me, phase=>Barrier(phase), !standard);
                else await CheckBossParty(run,me,scenario,phase=>Barrier(phase));
            }
            finally{tree.ProcessFrame-=service.Update;}
            return;
        }
        await RelicCmd.Obtain<DanTrial>(owner);
        await Barrier("started");
        async Task CheckFourPlayerDrum()
        {
            await WaitFor(()=>me.PlayerCombatState?.Phase==PlayerTurnPhase.Play,"drum ready");
            var enemy=me.Creature.CombatState!.Enemies.Single();
            var body=enemy.GetCreatureNode()!.Visuals.GetNode<Node2D>("%Visuals");
            Check("four-seat knots",body.Get("goal").AsInt32(),9);
            foreach(int hits in new[]{1,4,11})
            {
                Check("drum forecast",enemy.Monster!.NextMove.Intents.OfType<AttackIntent>().Single().Repeats,hits);
                var history=CombatManager.Instance.History;
                int before=history.Entries.Count();
                int turn=me.PlayerCombatState!.TurnNumber;
                manager.ActionQueueSynchronizer.RequestEnqueue(new EndPlayerTurnAction(me,turn));
                await WaitFor(()=>me.PlayerCombatState!.TurnNumber>turn && me.PlayerCombatState.Phase==PlayerTurnPhase.Play,"drum "+hits);
                Check("drum damage events per seat",history.Entries.Skip(before).OfType<DamageReceivedEntry>()
                    .Count(e=>e.Dealer==enemy && e.Receiver==me.Creature),hits);
            }
            Check("restore full goal next cycle",body.Get("remaining").AsInt32(),9);
        }
        async Task Win(string key,int multiplier)
        {
            await WaitFor(()=>me.PlayerCombatState?.Phase==PlayerTurnPhase.Play,key+" in combat");
            await Barrier(key+"-combat");
            var combat=(CombatRoom)run.CurrentRoom!;
            await CreatureCmd.Kill(combat.CombatState.Enemies.Where(e=>e.IsAlive).ToArray(),force:true);
            await CombatManager.Instance.CheckWinCondition();
            await WaitFor(()=>NOverlayStack.Instance?.Peek() is NRewardsScreen,key+" rewards");
            var screen=(NRewardsScreen)NOverlayStack.Instance!.Peek()!;
            var rewards=(RewardsSet)AccessTools.Field(typeof(NRewardsScreen),"_rewardsSet").GetValue(screen)!;
            Check(key+" relic rewards",rewards.Rewards.OfType<RelicReward>().Count(),multiplier);
            Check(key+" card rewards",rewards.Rewards.OfType<CardReward>().Count(),multiplier);
            if (id==2 && key=="unanimous")
            {
                await tree.ToSignal(tree.CreateTimer(.65),SceneTreeTimer.SignalName.Timeout);
                Check("late gold pickup",await manager.RewardsSetSynchronizer.SelectLocalReward(rewards.Rewards.OfType<GoldReward>().Single())?1:0,1);
            }
        }
        foreach (bool yes in new[]{false,true})
        {
            string key=yes?"unanimous":"decline";
            if(!yes)
            {
                foreach(var seat in run.Players)
                {
                    await CreatureCmd.SetMaxHp(seat.Creature,500);
                    await CreatureCmd.Heal(seat.Creature,500);
                }
                await manager.EnterRoomDebug(RoomType.Elite,MapPointType.Elite,ModelDb.Encounter<RattleOniFight>().ToMutable(),false);
                await CheckFourPlayerDrum();
            }
            else await manager.EnterRoomDebug(RoomType.Elite,MapPointType.Elite,ModelDb.Encounter<KnightsElite>().ToMutable(),false);
            var first=run.CurrentRoom;
            await Win(key,1);
            Check("locked until result",NMapScreen.Instance!.IsTravelEnabled?1:0,0);
            // Host last on decline, host first on acceptance. Seat 3 holds the relic.
            var timer=tree.CreateTimer(.35*(yes?id:5-id));
            await tree.ToSignal(timer,SceneTreeTimer.SignalName.Timeout);
            ReportLine($"SEAT {id} before vote modal={NModalContainer.Instance?.OpenModal?.GetType().Name} location={run.RunLocation}");
            var vote=manager.ProceedFromTerminalRewardsScreenAsync();
            await WaitFor(()=>NModalContainer.Instance?.OpenModal is NGenericPopup,key+" question");
            var modal=NModalContainer.Instance!.OpenModal;
            Check("same pending task",ReferenceEquals(vote,manager.ProceedFromTerminalRewardsScreenAsync())?1:0,1);
            AccessTools.Method(typeof(NGenericPopup),yes || id!=2?"OnYesButtonPressed":"OnNoButtonPressed").Invoke(modal,[null]);
            ReportLine($"SEAT {id} voted {key}");
            await vote;
            Check(key+" matching room",run.CurrentRoom!=first?1:0,yes?1:0);
            Check(key+" matching charge",owner.GetRelic<DanTrial>()!.TrialAct,yes?1:0);
            if(yes)
            {
                Check("same elite",run.CurrentRoom?.ModelId==first?.ModelId?1:0,1);
                await Win("rematch",me==owner?2:1);
                await manager.ProceedFromTerminalRewardsScreenAsync();
            }
            Check(key+" travel",NMapScreen.Instance.IsTravelEnabled?1:0,1);
            Check(key+" map open",NMapScreen.Instance.IsOpen?1:0,1);
            await Barrier(key+"-map");
        }
        await manager.EnterAct(1,false);
        await manager.EnterRoomDebug(RoomType.Elite,MapPointType.Elite,ModelDb.Encounter<KnightsElite>().ToMutable(),false);
        await Win("leave",1);
        await Barrier("before-disconnect");
        if (id!=4)
        {
            var vote=manager.ProceedFromTerminalRewardsScreenAsync();
            await WaitFor(()=>NModalContainer.Instance?.OpenModal is NGenericPopup,"disconnect question");
            AccessTools.Method(typeof(NGenericPopup),"OnYesButtonPressed").Invoke(NModalContainer.Instance!.OpenModal,[null]);
            await Barrier("three-yes",3);
            Check("still waiting for fourth",vote.IsCompleted?1:0,0);
            if (service is NetHostGameService host)
            {
                await tree.ToSignal(tree.CreateTimer(.45),SceneTreeTimer.SignalName.Timeout);
                host.OnPeerDisconnected(4,new NetErrorInfo(NetError.Quit,false));
            }
            await vote;
            Check("lost seat returns to map",NMapScreen.Instance!.IsOpen && NMapScreen.Instance.IsTravelEnabled?1:0,1);
            Check("lost seat keeps this act's charge",owner.GetRelic<DanTrial>()!.TrialAct,1);
            await Barrier("disconnect-map",3);
        }
        tree.ProcessFrame-=service.Update;
    }
}
