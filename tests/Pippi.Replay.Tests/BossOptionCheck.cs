using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Acts;
using MegaCrit.Sts2.Core.Models.Characters;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Saves;
using MegaCrit.Sts2.Core.Unlocks;
using Pippi.PippiCode.Ancients;
using Pippi.PippiCode.Monsters;
using PippiCharacter=Pippi.PippiCode.Character.Pippi;

public static partial class ReplayCheck
{
    private static async Task VerifyBossOption(NGame game,string suite)
    {
        void Yes(string label,bool value)=>Check(label,value?1:0,1);
        var config=ModType("Settings.PippiAudioSettings");
        var option=config.GetProperty("PippiBossesOnly")!;
        var ancient=config.GetProperty("PippiAncientsOnly")!;
        Yes("opt-in default",!(bool)option.GetValue(null)!);
        var key="PIPPI-"+StringHelper.Slugify(option.Name);
        var title=LocString.GetIfExists("settings_ui",key+".title")?.GetFormattedText();
        ReportLine("SETTING "+title);
        Yes("localized setting",title=="必定遇到 Pippi Mod Boss");
        Yes("tooltip",LocString.GetIfExists("settings_ui",key+".hover.desc")?.GetFormattedText().Contains("A10")==true);
        var manager=RunManager.Instance;
        var tree=(SceneTree)Engine.GetMainLoop();
        async Task Pause()=>await tree.ToSignal(tree.CreateTimer(.45),SceneTreeTimer.SignalName.Timeout);
        bool high=suite.Contains("high"),dread=suite.Contains("dread"),pippi=suite.Contains("pippi");
        bool on=!suite.Contains("off"),both=suite.Contains("both");
        if(suite.Contains("ui")){
            var configModel=BaseLib.Config.ModConfigRegistry.Get("Pippi")!;
            var panel=new VBoxContainer { Visible=false };
            tree.Root.AddChild(panel);
            configModel.SetupConfigUI(panel);
            await Pause();
            var rows=panel.FindChildren("*","",true,false).OfType<BaseLib.Config.UI.NConfigOptionRow>().ToList();
            var names=rows.Select(row=>row.Name.ToString()).ToList();
            ReportLine("CONFIG ROWS "+string.Join(", ",names));
            Yes("boss toggle immediately follows ancient toggle",names.IndexOf("PippiAncientsOnly")>=0 &&
                names.IndexOf("PippiBossesOnly")==names.IndexOf("PippiAncientsOnly")+1);
            var bossRow=rows.Single(row=>row.Name.ToString()=="PippiBossesOnly");
            Yes("interactive toggle built",bossRow.SettingControl!=null && bossRow.SettingControl.IsInsideTree());
            panel.QueueFree();
            await Pause();
        }
        if(suite.Contains("wire"))VerifyHostMode();
        if(suite.Contains("matrix"))VerifyBossSeeds();
        option.SetValue(null,on);
        ancient.SetValue(null,both);
        SaveManager.Instance.Progress.MarkFtueAsComplete("map_select_ftue");
        var player=pippi?Player.CreateForNewRun<PippiCharacter>(UnlockState.all,1)
            :Player.CreateForNewRun<Ironclad>(UnlockState.all,1);
        var run=await game.StartNewSingleplayerRun(player,false,
            [ModelDb.Act<Overgrowth>(),ModelDb.Act<Hive>(),ModelDb.Act<Glory>()],[],
            "BOSSPICK",dread?GameMode.Dread:GameMode.Standard,false,high?10:0,null);
        void Inspect(RunState state,string stage)
        {
            var one=state.Acts[0];var two=state.Acts[1];var three=state.Acts[2];
            ReportLine($"{stage} {one.BossEncounter.Id} {two.BossEncounter.Id} {three.BossEncounter.Id} {three.SecondBossEncounter?.Id}");
            Yes("run remembers switch",state.Modifiers.OfType<PippiBossRules>().Any()==on);
            Yes("not custom",!state.IsCustomGame);
            Yes("double only at A10",three.HasSecondBoss==high);
            if(high)Yes("two distinct bosses",three.BossEncounter.Id!=three.SecondBossEncounter!.Id);
            if(on){
                Yes("main menu",one.BossEncounter is MainMenuEncounter);
                Yes("Chirou",two.BossEncounter is ChirouFight);
                Yes("Taiko last",(three.SecondBossEncounter??three.BossEncounter) is TaikoFinalFight);
                if(high)Yes("ordinary first boss",three.BossEncounter is not TaikoFinalFight);
            }else if(!pippi){
                Yes("normal pools with option off",one.BossEncounter is not MainMenuEncounter &&
                   two.BossEncounter is not ChirouFight && three.BossEncounter is not TaikoFinalFight &&
                   three.SecondBossEncounter is not TaikoFinalFight);
            }
            if(!pippi){
                Yes("no Pippi regulars or elites",state.Acts.Take(3).SelectMany(a=>
                   a.GetRoomsDebug().normalEncounters.Concat(a.GetRoomsDebug().eliteEncounters))
                   .All(x=>x is not (PippiFirstActEncounter or RattleOniFight or PippiHiveEncounter or HiveEliteEncounter or LateEncounter)));
                Yes("ancients independent",(one.Ancient is ManiMari && two.Ancient is Mocha && three.Ancient is Yuzu)==both);
            }
        }
        Inspect(run,"generated");
        option.SetValue(null,!on);
        foreach(int index in new[]{1,2}){
            await manager.EnterAct(index,false);
            await Pause();
            var act=run.Act;
            var last=act.SecondBossEncounter??act.BossEncounter;
            Yes("boss map assets",last.MapNodeAssetPaths.All(path=>ResourceLoader.Exists(path)));
            if(dread){
                ReportLine("DOMINION "+run.Dominion?.Description.GetFormattedText());
                Yes("last boss determines Dread",run.Dominion?.Id==last.GetDominion()?.Id);
                if(on && index==2)Yes("ritual dominion",run.Dominion is TaikoDominion);
            }
        }
        Inspect(RunState.FromSerializable(manager.ToSave(null)),"restored after flipping preference");
        if(on && !high && !pippi){
            await manager.EnterRoomDebug(MegaCrit.Sts2.Core.Rooms.RoomType.Boss,MegaCrit.Sts2.Core.Map.MapPointType.Boss,
                run.Act.BossEncounter.ToMutable(),false);
            await WaitFor(()=>player.PlayerCombatState?.Phase.ToString()=="Play","non-Pippi boss room");
            Yes("Ironclad can fight Taikonator",player.Creature.CombatState!.Enemies.Single().Monster is Taikonator);
        }
        if(on && high){
            var rooms=run.Act.GetRoomsDebug();
            rooms.bossEncountersVisited=1;
            var saved=RunState.FromSerializable(manager.ToSave(null));
            Yes("resume between bosses",saved.Act.GetRoomsDebug().NextBossEncounter is TaikoFinalFight);
            rooms.bossEncountersVisited=0;
        }
    }

    private static void VerifyBossSeeds()
    {
        var config=ModType("Settings.PippiAudioSettings").GetProperty("PippiBossesOnly")!;
        var apply=AccessTools.Method(typeof(PippiBossRules),"Apply");
        int bad=0,swaps=0,kept=0;
        foreach(var mode in new[]{GameMode.Standard,GameMode.Dread})
        foreach(bool custom in new[]{false,true})
        foreach(bool pippi in new[]{false,true})
        foreach(bool on in new[]{false,true})
        for(int i=0;i<24;i++)
        {
            config.SetValue(null,on);
            var pl=pippi?Player.CreateForNewRun<PippiCharacter>(UnlockState.all,1)
                :Player.CreateForNewRun<Ironclad>(UnlockState.all,1);
            ActModel first=i%2==0?ModelDb.Act<Overgrowth>():ModelDb.Act<Underdocks>();
            var r=RunState.CreateForNewRun([pl],[first.ToMutable(),ModelDb.Act<Hive>().ToMutable(),ModelDb.Act<Glory>().ToMutable()],
                [],mode,custom,0,"BOSS"+i);
            foreach(var a in r.Acts)a.GenerateRooms(r);
            var last=r.Acts[2];
            bool dual=i%3!=0;
            var native=last.AllEncounters.First(x=>x.RoomType==MegaCrit.Sts2.Core.Rooms.RoomType.Boss && x is not TaikoFinalFight && x.Id!=last.BossEncounter.Id);
            if(dual){
                if(pippi && !custom && i%2==0)last.SetBossEncounter(ModelDb.Encounter<TaikoFinalFight>());
                last.SetSecondBossEncounter(native);
            }
            var originals=r.Acts.Select(a=>a.BossEncounter.Id).ToArray();
            var other=last.SecondBossEncounter;
            var before=last.BossEncounter;
            int Counter()=>(int)AccessTools.Field(r.Rng.UpFront.GetType(),"_counter").GetValue(r.Rng.UpFront)!;
            var rng=Counter();
            apply.Invoke(null,[r]);
            if(Counter()!=rng)bad++;
            if(!on||custom){
                if(!r.Acts.Select(a=>a.BossEncounter.Id).SequenceEqual(originals)||last.SecondBossEncounter!=other||r.Modifiers.OfType<PippiBossRules>().Any())bad++;
                continue;
            }
            if(r.Acts[0].BossEncounter is not MainMenuEncounter || r.Acts[1].BossEncounter is not ChirouFight ||
                (last.SecondBossEncounter??last.BossEncounter) is not TaikoFinalFight || last.HasSecondBoss!=dual)bad++;
            if(!dual)continue;
            if(before is TaikoFinalFight){swaps++;if(last.BossEncounter!=other)bad++;}
            else{kept++;if(last.BossEncounter!=before)bad++;}
        }
        Check("384 seeded room selections and unchanged RNG",bad,0);
        Check("tested swap branch",swaps>0?1:0,1);
        Check("tested preserve branch",kept>0?1:0,1);
        ReportLine($"SWAP {swaps} KEEP {kept}");
    }
}
