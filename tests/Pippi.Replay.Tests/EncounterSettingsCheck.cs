using System.Reflection;
using BaseLib.Config;
using BaseLib.Config.UI;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Multiplayer;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Acts;
using MegaCrit.Sts2.Core.Models.Characters;
using MegaCrit.Sts2.Core.Models.Events;
using MegaCrit.Sts2.Core.Multiplayer.Game;
using MegaCrit.Sts2.Core.Multiplayer.Game.Lobby;
using MegaCrit.Sts2.Core.Multiplayer.Messages.Lobby;
using MegaCrit.Sts2.Core.Multiplayer.Serialization;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Saves;
using MegaCrit.Sts2.Core.Unlocks;
using Pippi.PippiCode.Act4;
using Pippi.PippiCode.Ancients;
using Pippi.PippiCode.Monsters;
using PippiCharacter = Pippi.PippiCode.Character.Pippi;

public static partial class ReplayCheck
{
    private static readonly string[] Exclusions =
        ["ExcludePippiAncients", "ExcludePippiMonsters", "ExcludePippiElites", "ExcludePippiBosses", "ExcludePpy", "ExcludePippiEvents"];

    private static PropertyInfo Option(string key) => ModType("Settings.PippiAudioSettings").GetProperty(key)!;

    private static void ConfigureExclusions(int mask)
    {
        Option("PippiAncientsOnly").SetValue(null, false);
        Option("PippiBossesOnly").SetValue(null, false);
        for (int i = 0; i < Exclusions.Length; i++)
            Option(Exclusions[i]).SetValue(null, (mask & (1 << i)) != 0);
    }

    private static int ExclusionMask(RunState run)
    {
        var method = AccessTools.Method(ModType("Settings.EncounterSettings"), "Blocks");
        var kind = method.GetParameters()[1].ParameterType;
        int mask = 0;
        for (int i = 0; i < Exclusions.Length; i++)
            if ((bool)method.Invoke(null, [run, Enum.ToObject(kind, 1 << i)])!) mask |= 1 << i;
        return mask;
    }

    private static void VerifyExclusionControls()
    {
        var config = ModConfigRegistry.Get("Pippi")!;
        var tree = (SceneTree)Engine.GetMainLoop();
        var panel = new VBoxContainer { Visible = false };
        tree.Root.AddChild(panel);
        config.SetupConfigUI(panel);
        var rows = panel.FindChildren("*", "", true, false).OfType<NConfigOptionRow>()
            .ToDictionary(r => r.Name.ToString());
        NConfigTickbox Box(string key) => (NConfigTickbox)rows[key].SettingControl;
        foreach (var name in Exclusions)
        {
            var prefix = "PIPPI-" + StringHelper.Slugify(name);
            foreach (var suffix in new[]{".title",".hover.desc"})
                Check("Localized " + prefix + suffix, LocString.Exists("settings_ui",prefix+suffix) ? 1 : 0, 1);
            Check("Opt-in " + name, Box(name).IsEnabled && !Box(name).IsTicked ? 1 : 0, 1);
        }
        foreach (var pair in new[]{("PippiAncientsOnly",Exclusions[0]),("PippiBossesOnly",Exclusions[3])})
        foreach (var (first, other) in new[]{pair,(pair.Item2,pair.Item1)})
        {
            Box(first).ForceToggleTick();
            Check("Locks " + other, !Box(other).IsEnabled && !Box(other).IsTicked ? 1 : 0, 1);
            // Even a synthetic toggle bypassing the native disabled-input check cannot set both.
            Box(other).ForceToggleTick();
            Check("Rejects conflict " + first, Box(first).IsTicked && !Box(other).IsTicked &&
                (bool)Option(first).GetValue(null)! && !(bool)Option(other).GetValue(null)! ? 1 : 0, 1);
            Box(first).ForceToggleTick();
            Check("Unlocks " + other, Box(other).IsEnabled ? 1 : 0, 1);
        }
        foreach(var name in Exclusions) Box(name).ForceToggleTick();
        config.Save();
        ConfigureExclusions(0);
        config.Load();
        config.ConfigReloaded();
        Check("Reload restores all exclusions",Exclusions.Count(k=>Box(k).IsTicked),6);
        Check("Reload locks both force switches",!Box("PippiBossesOnly").IsEnabled && !Box("PippiAncientsOnly").IsEnabled ? 1 : 0,1);
        AccessTools.Method(typeof(ModConfig),"RestoreDefaultsNoConfirm").Invoke(config,null);
        Check("Reset unlocks both",Box("PippiAncientsOnly").IsEnabled && Box("PippiBossesOnly").IsEnabled &&
            Exclusions.All(k=>!Box(k).IsTicked) ? 1 : 0,1);
        panel.Free();
    }

    private static void VerifyExclusionWire()
    {
        foreach(var mask in new[]{0,1,2,4,8,16,21,31,32,42,63})
        {
            ConfigureExclusions(mask);
            var service=DispatchProxy.Create<INetHostGameService,LightLobbyProxy>();
            var listener=DispatchProxy.Create<IStartRunLobbyListener,LightLobbyProxy>();
            NetGameType role=NetGameType.Host;
            LobbyBeginRunMessage? sent=null;
            var net=(LightLobbyProxy)(object)service;
            net.OnCall=(m,args)=>{
                if(m.Name=="get_Type")return role;
                if(m.Name=="get_NetId")return role==NetGameType.Host?1UL:2UL;
                if(m.Name=="SendMessage" && args?.FirstOrDefault() is LobbyBeginRunMessage msg){sent=msg;throw new PacketCaptured();}
                return null;
            };
            var host=new StartRunLobby(GameMode.Dread,false,service,listener,4);
            CharacterModel[] characters=[ModelDb.Character<Ironclad>(),ModelDb.Character<PippiCharacter>()];
            for(int i=0;i<2;i++)host.Players.Add(new StartRunLobbyPlayer{
                id=(ulong)i+1,character=characters[i],unlockState=UnlockState.all.ToSerializable()});
            try { AccessTools.Method(typeof(StartRunLobby),"BeginRunForAllPlayers").Invoke(host,["EXCLUDEWIRE",new List<ModifierModel>()]); }
            catch(TargetInvocationException e) when(e.InnerException is PacketCaptured){}
            var writer=new PacketWriter();
            (sent ?? throw new InvalidOperationException("Missing lobby packet")).Serialize(writer);
            var reader=new PacketReader(); reader.Reset(writer.Buffer);
            var incoming=new LobbyBeginRunMessage();incoming.Deserialize(reader);
            role=NetGameType.Client;
            ConfigureExclusions(63 ^ mask);
            var remote=DispatchProxy.Create<INetClientGameService,LightLobbyProxy>();
            ((LightLobbyProxy)(object)remote).OnCall=net.OnCall;
            var client=new StartRunLobby(GameMode.Dread,false,remote,listener,4);
            RunState? peer=null;
            ((LightLobbyProxy)(object)listener).OnCall=(m,args)=>{
                if(m.Name=="BeginRun" && args!=null){
                    var players=client.GeneratePlayers((string)args[0]!);
                    var acts=((IEnumerable<ActModel>)args[1]!).Select(a=>a.IsMutable?a:a.ToMutable()).ToArray();
                    peer=RunState.CreateForNewRun(players,acts,[],GameMode.Dread,false,10,(string)args[0]!);
                }
                return null;
            };
            AccessTools.Method(typeof(StartRunLobby),"HandleLobbyBeginRunMessage").Invoke(client,[incoming,1UL]);
            Check("Host overrides opposite client mask " + mask, ExclusionMask(peer!),mask);
            Check("No lobby-only marker in run",peer!.Modifiers.Count(m=>m.GetType().Name=="PippiEncounterSelection"),0);
        }
    }

    private static bool IsPartyModEncounter(EncounterModel e) =>
        e is PippiFirstActEncounter or RattleOniFight or MainMenuEncounter or PippiHiveEncounter or HiveEliteEncounter or LateEncounter;

    private static void VerifyExclusionMatrix()
    {
        var manager=RunManager.Instance;
        var old=manager.DebugOnlyGetState();
        var set=AccessTools.PropertySetter(typeof(RunManager),"State");
        int cases=0, failuresInPools=0, leaks=0;
        var allowedAncients=new HashSet<Type>();
        try
        {
            foreach(var mode in new[]{GameMode.Standard,GameMode.Dread})
            foreach(bool underdocks in new[]{false,true})
            for(int mask=0;mask<64;mask++)
            {
                ConfigureExclusions(mask);
                ActModel first=underdocks?ModelDb.Act<Underdocks>():ModelDb.Act<Overgrowth>();
                var player=Player.CreateForNewRun<PippiCharacter>(UnlockState.all,1);
                var state=RunState.CreateForNewRun([player],[first.ToMutable(),ModelDb.Act<Hive>().ToMutable(),
                    ModelDb.Act<Glory>().ToMutable()],[],mode,false,10,"EXCLUDE"+cases);
                set.Invoke(manager,[state]);
                ConfigureExclusions(63 ^ mask);
                manager.GenerateRooms();
                if(ExclusionMask(state)!=mask) failuresInPools++;
                if((mask&32)!=0 && ModelDb.Event<Pippi.PippiCode.Progression.Events.F2>().IsAllowed(state)) leaks++;
                foreach(var act in state.Acts)
                {
                    void Pool(IEnumerable<EncounterModel> pool, int bit, Func<EncounterModel,bool> category)
                    {
                        var actual=pool.Select(e=>e.Id).ToHashSet();
                        var expected=act.AllEncounters.Where(category).Where(e=>(mask&bit)==0 || !IsPartyModEncounter(e)).Select(e=>e.Id);
                        if(!actual.SetEquals(expected)) failuresInPools++;
                    }
                    Pool(act.AllWeakEncounters,2,e=>e.RoomType==RoomType.Monster && e.IsWeak);
                    Pool(act.AllRegularEncounters,2,e=>e.RoomType==RoomType.Monster && !e.IsWeak);
                    Pool(act.AllEliteEncounters,4,e=>e.RoomType==RoomType.Elite);
                    Pool(act.AllBossEncounters,8,e=>e.RoomType==RoomType.Boss);
                    var rooms=act.GetRoomsDebug();
                    if(act.Ancient is ManiMari or Mocha or Yuzu){
                        if((mask&1)!=0)leaks++;
                        allowedAncients.Add(act.Ancient.GetType());
                    }
                    if((mask&2)!=0 && rooms.normalEncounters.Any(IsPartyModEncounter))leaks++;
                    if((mask&4)!=0 && rooms.eliteEncounters.Any(IsPartyModEncounter))leaks++;
                    if((mask&8)!=0 && (IsPartyModEncounter(act.BossEncounter) ||
                        act.SecondBossEncounter is {} second && IsPartyModEncounter(second)))leaks++;
                }
                cases++;
            }
            foreach(bool pippi in new[]{true,false})
            foreach(bool forceBoss in new[]{true,false})
            {
                ConfigureExclusions(forceBoss ? 1 | 2 | 4 | 16 : 2 | 4 | 8 | 16);
                Option(forceBoss ? "PippiBossesOnly" : "PippiAncientsOnly").SetValue(null,true);
                var player=pippi ? Player.CreateForNewRun<PippiCharacter>(UnlockState.all,1)
                    : Player.CreateForNewRun<Ironclad>(UnlockState.all,1);
                var state=RunState.CreateForNewRun([player],[ModelDb.Act<Overgrowth>().ToMutable(),
                    ModelDb.Act<Hive>().ToMutable(),ModelDb.Act<Glory>().ToMutable()],[],GameMode.Dread,false,10,"MIXED");
                set.Invoke(manager,[state]);
                manager.GenerateRooms();
                bool ancients=state.Acts[0].Ancient is ManiMari && state.Acts[1].Ancient is Mocha &&
                    state.Acts[2].Ancient is Yuzu;
                bool bosses=state.Acts[0].BossEncounter is MainMenuEncounter && state.Acts[1].BossEncounter is ChirouFight &&
                    state.Acts[2].SecondBossEncounter is TaikoFinalFight;
                Check($"Independent forced draws Pippi={pippi} bosses={forceBoss}",
                    ancients==!forceBoss && bosses==forceBoss ? 1 : 0,1);
                Check("No other forced encounters",state.Acts.All(a=>!a.AllRegularEncounters.Any(IsPartyModEncounter) &&
                    !a.AllEliteEncounters.Any(IsPartyModEncounter))?1:0,1);
            }
        }
        finally { set.Invoke(manager,[old]); }
        Check("Both modes and Act I variants, all 64 combinations",cases,256);
        Check("Exact weak, regular, elite and boss pools",failuresInPools,0);
        Check("No excluded encounters drawn",leaks,0);
        Check("Allowed Pippi ancients still appear",allowedAncients.Count,3);
    }

    private static async Task VerifyEncounterSettings(NGame game, bool skip)
    {
        VerifyExclusionControls();
        VerifyExclusionWire();
        int mask=skip?63:47;
        ConfigureExclusions(mask);
        SaveManager.Instance.Progress.MarkFtueAsComplete("map_select_ftue");
        var player=Player.CreateForNewRun<PippiCharacter>(UnlockState.all,1);
        var run=await game.StartNewSingleplayerRun(player,true,[ModelDb.Act<Overgrowth>(),ModelDb.Act<Hive>(),ModelDb.Act<Glory>()],
            [],"EXCLUSIONROUTE",skip?GameMode.Dread:GameMode.Standard,false,10,null);
        var manager=RunManager.Instance;
        Check("Single player mask",ExclusionMask(run),mask);
        Check("A10 still has two distinct bosses",run.Acts[2].SecondBossEncounter is {} b &&
            b.Id!=run.Acts[2].BossEncounter.Id && !IsPartyModEncounter(b) && !IsPartyModEncounter(run.Acts[2].BossEncounter)?1:0,1);
        VerifyExclusionMatrix();
        ConfigureExclusions(63 ^ mask);
        var save=manager.ToSave(null);
        Check("Native restore keeps exclusions",ExclusionMask(RunState.FromSerializable(save)),mask);
        var packet=new PacketWriter(); save.Serialize(packet);
        var reader=new PacketReader();reader.Reset(packet.Buffer);
        var received=new SerializableRun();received.Deserialize(reader);
        Check("Reconnect packet keeps exclusions",ExclusionMask(RunState.FromSerializable(received)),mask);
        await manager.EnterAct(2,false);
        if(skip)Check("Dread uses the actual second boss",run.Dominion?.Id==run.Act.SecondBossEncounter!.GetDominion()?.Id?1:0,1);
        await manager.EnterNextAct();
        Check("Correct third-act ending",run.CurrentRoom is EventRoom room &&
            (skip ? room.CanonicalEvent is TheArchitect : room.CanonicalEvent is PpyBeforeFourthAct) ? 1 : 0,1);
        if (!skip)
        {
            await WaitFor(FourthOptionVisible, "summit options");
            var skipButton=MegaCrit.Sts2.Core.Nodes.Rooms.NEventRoom.Instance!.Layout!.GetNode<TextureButton>("PippiSkip");
            Check("Skip available on first line",skipButton.IsVisibleInTree() && skipButton.TextureNormal != null ? 1 : 0,1);
            skipButton.EmitSignal(BaseButton.SignalName.Pressed);
            await WaitFor(()=>run.CurrentActIndex==3 && run.CurrentRoom is MapRoom, "fourth-act map");
            Check("BanchoBot and ppy remain in Act IV",run.Act.Ancient is BanchoBot &&
                run.Act.BossEncounter is PpyEncounter ? 1 : 0,1);
        }
    }
}
