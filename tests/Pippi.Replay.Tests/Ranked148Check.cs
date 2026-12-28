using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Map;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Encounters;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Nodes.Screens.Settings;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;
using Pippi.PippiCode.Cards;
using Pippi.PippiCode.Powers;
using Wound = MegaCrit.Sts2.Core.Models.Cards.Wound;

public static partial class ReplayCheck
{
    private static async Task Frames148(int count)
    {
        var tree=(SceneTree)Engine.GetMainLoop();
        while(count-->0) await tree.ToSignal(tree,SceneTree.SignalName.ProcessFrame);
    }

    private static async Task Shot148(string name)
    {
        await Frames148(4);
        var tree=(SceneTree)Engine.GetMainLoop();
        using var frame=tree.Root.GetTexture().GetImage();
        Check(name+" screenshot", (int)frame.SavePng(Path.Combine(Path.GetDirectoryName(Report!)!,name+".png")),0);
    }

    private static async Task Settings148()
    {
        var tree=(SceneTree)Engine.GetMainLoop();
        var tab=tree.Root.FindChildren("PippiTab","",true,false).OfType<NSettingsTab>().First();
        var manager=tab.GetParent<NSettingsTabManager>();
        var panel=tree.Root.FindChildren("PippiSettings","",true,false).OfType<NSettingsPanel>().First();
        ReportLine("TAB "+tab.GetPath());
        var stack=manager.GetParent<NSettingsScreen>().GetParent<MegaCrit.Sts2.Core.Nodes.Screens.MainMenu.NSubmenuStack>();
        stack.PushSubmenuType<NSettingsScreen>();
        await Frames148(8);
        for(int i=0;i<4;i++) AccessTools.Method(manager.GetType(),"TabRight").Invoke(manager,null);
        await Frames148(40);
        Check("Pippi tab reachable from native settings",panel.IsVisibleInTree()?1:0,1);
        Check("Event switch", panel.FindChild("ExcludePippiEvents",true,false)!=null?1:0,1);
        Check("Audio source",panel.FindChild("BeatmapListening",true,false)!=null?1:0,1);
        ReportLine("Rect "+tab.GetGlobalRect()+" PANEL "+panel.GetGlobalRect());
        await Shot148("settings");
        AccessTools.Method(manager.GetType(),"TabLeft").Invoke(manager,null);
        Check("Return to Input",panel.Visible?1:0,0);
    }

    private sealed partial class CombatCheck
    {
        internal async Task Verify148(string suite,bool light)
        {
            bool visual=suite.Contains("-visual-");
            void Yes(string name,bool value)=>Check(name,value?1:0,1);
            await WaitFor(()=>State.Phase==PlayerTurnPhase.Play,"148 first turn");
            var hud=NRun.Instance!.GlobalUi;
            if(suite.EndsWith("player"))
            {
                var dock=hud.GetNode<Control>("PippiNowPlaying");
                var cue=hud.GetNode<AudioStreamPlayer>("PippiBeatmapSfx");
                var drawer=hud.GetNode<Panel>("PippiLibrary");
                void Click(Node n,string key)=>n.FindChild(key,true,false).EmitSignal(BaseButton.SignalName.Pressed);
                var run=player.RunState;
                await CardPileCmd.Add(run.CreateCard<Quaver>(player),PileType.Deck);
                await CardPileCmd.Add(run.CreateCard<Quaver>(player),PileType.Deck);
                await CardPileCmd.Add(run.CreateCard<Circles>(player),PileType.Deck);
                Click(dock,"OpenLibrary");
                await Frames148(4);
                Yes("Open library",drawer.Visible);
                var entries=drawer.FindChildren("Song*","",true,false).OfType<Button>().ToArray();
                Check("One entry per distinct permanent chart",entries.Length,
                    player.Deck.Cards.OfType<BeatmapCard>().Select(c=>c.Id).Distinct().Count());
                Yes("No duplicate tracks",entries.Length < player.Deck.Cards.OfType<BeatmapCard>().Count());
                int changes=State.Hand.Cards.Count;
                Click(drawer,"Song0");
                await WaitFor(()=>cue.Playing,"Full playback");
                Yes("Play from start",cue.GetPlaybackPosition()<2);
                var song=cue.Stream!;
                ReportLine("Length "+song.GetLength());
                Yes("Full length",song.GetLength()>90);
                Click(drawer,"Play");
                Yes("Pause",cue.StreamPaused);
                Click(drawer,"Play");
                Yes("Resume",!cue.StreamPaused);
                drawer.GetNode<HSlider>("Seek").Value=45;
                await WaitFor(()=>cue.GetPlaybackPosition() is >=44 and <51, "Native seek to 45 seconds");
                Yes("Seek",cue.GetPlaybackPosition()>=44);
                if(visual) await Shot148("player");
                Click(drawer,"Next");
                await WaitFor(()=>cue.Stream!=song,"Next song");
                Click(drawer,"Previous");
                await WaitFor(()=>cue.Stream==song,"Previous song");
                Check("No extra draw",State.Hand.Cards.Count,changes);
                Click(drawer,"Source");
                Click(drawer,"Close");
                await Play<TowerOfHeaven>();
                Yes("Manual playback independent of combat",cue.Stream==song);
                await CreatureCmd.Kill(Combat.Enemies.Where(e=>e.IsAlive).ToArray(),force:true);
                await CombatManager.Instance.CheckWinCondition();
                await Frames148(10);
                Yes("Pin survives combat end",cue.Playing&&cue.Stream==song);
                await RunManager.Instance.EnterRoomDebug(RoomType.Monster,MapPointType.Monster,
                    ModelDb.Encounter<BowlbugsWeak>().ToMutable(),false);
                await WaitFor(()=>State.Phase==PlayerTurnPhase.Play,"Next room ready");
                Yes("Pin survives room change without duplicate player",cue.Playing&&cue.Stream==song&&hud.GetNode("PippiBeatmapSfx")==cue);
                Click(dock,"LockMusic");
                Yes("Unpin without a chart clears sound",cue.Stream==null&&!cue.Playing);
                await Play<Circles>();
                await WaitFor(()=>cue.Playing,"Auto follow");
                Yes("Circles starts at the map preview",cue.GetPlaybackPosition() is >2.3f and <6f);
                return;
            }
            if (suite.EndsWith("motions"))
            {
                var body=(Node2D)Owner.GetCreatureNode()!.Body!;
                Engine.TimeScale=1;
                var actor=body.Get("_player").AsGodotObject();
                var rig=actor.Get("rig").AsGodotObject();
                for(int i=0;i<6;i++)
                {
                    actor.Set("idle_time",0f);
                    actor.Set("next_flourish",i);
                    actor.Call("relaxed_pose",.01f);
                    actor.Set("idle_time",225f+new float[]{10,37,26,30,43,30}[i]);
                    await Frames148(3);
                    Yes("Floating style "+i,rig.Get("afloat").AsBool());
                    if(visual) await Shot148("idle-"+i);
                }
                body.SetProcess(false);
                foreach(var key in new[]{"aim_lock","kiai_time","genryuu_kaiko","sidetracked_day","song_select","skip_intro"})
                {
                    body.Call("begin_card_motion",key,light,true,new Vector2(960,360),false);
                    var play=actor.Get("play").AsGodotObject();
                    Yes("Skill "+key,!play.Get("attack").AsBool());
                    var contact=play.Get("track").AsGodotObject().Get("contact").AsSingle();
                    for(int i=0; i<contact+3; i++) actor.Call("step",1f/60,1f,"idle",0f,0);
                    Yes("Still in "+key,play.Get("id").AsString()==key);
                    if(visual) await Shot148(key);
                }
                return;
            }
            await EmptyHand();
            foreach(var mob in Combat.HittableEnemies.ToArray())
            {
                await CreatureCmd.GainMaxHp(mob,3000);
                await CreatureCmd.Heal(mob,3000);
            }
            // A10 starts the fixture with Weak and Frail. Compare unmodified numbers.
            if (Owner.HasPower<WeakPower>()) await PowerCmd.Remove<WeakPower>(Owner);
            if (Owner.HasPower<FrailPower>()) await PowerCmd.Remove<FrailPower>(Owner);
            void Face<T>(int regular,int plus) where T:CardModel
            {
                var card=Combat.CreateCard<T>(player);
                for(int level=0; level<2;level++)
                {
                    if(level!=0) CardCmd.Upgrade(card);
                    if (light) Check(card.Id+" level "+level,card.EnergyCost.GetWithModifiers(CostModifiers.None),level==0?regular:plus);
                    string text=card.GetDescriptionForPile(PileType.Hand);
                    Yes(card.Id+" rendered "+level,!text.Contains('{')&&!text.Contains("MISSING")&&!string.IsNullOrEmpty(text));
                    ReportLine(card.Id+" "+text.Replace('\n',' '));
                }
            }
            Face<DeleteBeatmap>(1,1); Face<SidetrackedDay>(1,1); Face<MapEditor>(1,1); Face<SongSelect>(1,0);
            Face<SkipIntro>(2,1); Face<KiaiTime>(3,3); Face<SliderTick>(1,1); Face<KyouranHeyKids>(1,1);
            Face<AimLock>(2,1); Face<SideToSide>(1,1); Face<ComboBreak>(1,1); Face<AscensionToHeaven>(2,2);
            Face<SaveMe>(1,0); Face<GenryuuKaiko>(3,2); Face<Bookmark>(1,1); Face<BreakSection>(1,1);
            Face<MyLove>(1,1); Face<RelaxMod>(3,3);
            if(!light) return;
            if (suite.EndsWith("loss"))
            {
                await Play<ComboBreak>(true);
                var dividend=Owner.Powers.OfType<ComboDividendPower>().Single();
                Check("Upgraded threshold",dividend.Amount,90);
                SetReviewedCombo(230);
                int baseEnergy=State.Energy;
                const MegaCrit.Sts2.Core.ValueProps.ValueProp hit=MegaCrit.Sts2.Core.ValueProps.ValueProp.Unpowered|MegaCrit.Sts2.Core.ValueProps.ValueProp.Unblockable;
                await CreatureCmd.Damage(_context,Owner,8,hit,Enemy);
                Check("Injury costs 40",ComboAmount,190);
                Check("Partial loss retained",State.Energy,baseEnergy);
                await CreatureCmd.Damage(_context,Owner,10,hit,Enemy);
                Check("Two hits reach 90",State.Energy,baseEnergy+1);
                SetReviewedCombo(180);
                await Play<ComboX2>();
                Check("Double first",ComboAmount,360);
                int beforeEnd=State.Energy;
                await HookEndForCharts();
                Check("Halved",ComboAmount,180);
                Check("No energy lost at turn end",State.Energy,beforeEnd);
                await dividend.AfterEnergyReset(player);
                Check("Dividends paid at reset",State.Energy,beforeEnd+2);
                await dividend.AfterEnergyReset(player);
                Check("Not paid twice",State.Energy,beforeEnd+2);
                return;
            }
            if(suite.EndsWith("resources"))
            {
                await Play<ComboBreak>();
                int energy=State.Energy;
                SetReviewedCombo(241);
                await Play<AimLock>();
                Check("Pay half rounded up",ComboAmount,120);
                Check("Artifact",Owner.GetPowerAmount<ArtifactPower>(),1);
                await PowerCmd.Remove<ArtifactPower>(Owner);
                Check("Pay triggers dividend",State.Energy,energy+1);
                await Play<KiaiTime>(true);
                Check("Kiai clears combo",ComboAmount,0);
                Check("Kiai clears BPM",Bpm,0);
                Check("Clear triggers dividend",State.Energy,energy+2);
                await Tempo29(150);
                SetReviewedCombo(300);
                int health=AllHp29();
                await Play<SliderTick>();
                Check("Slider hits",health-AllHp29(),12);
                SetReviewedCombo(360);
                health=AllHp29();
                await Play<KyouranHeyKids>(true);
                Check("Kyouran",health-AllHp29(),45);
                SetReviewedCombo(200);
                health=AllHp29();
                await Play<SideToSide>();
                Check("Left and right",health-AllHp29(),36);
                SetReviewedCombo(120);
                health=AllHp29();
                await Play<AscensionToHeaven>();
                ReportLine("Ascension damage "+(health-AllHp29())+" after combo "+ComboAmount);
                Check("Four hits from 120 Combo",health-AllHp29(),16);
                Check("Ascension clears combo",ComboAmount,0);
                await EmptyHand();
                await PowerCmd.Apply<StrengthPower>(_context,Enemy,12,Owner,null);
                await Play<GenryuuKaiko>();
                Check("Reset strength",Enemy.GetPowerAmount<StrengthPower>(),0);
                await Play<Bookmark>(true);
                health=AllHp29();
                await Play<DefendPippi>();
                Check("Marked bonus",health-AllHp29(),2);
                int block=Owner.Block;
                int songBonus=1;
                await Play<SaveMe>();
                Check("Save Me and song change",Owner.Block-block,45+songBonus);
                var lockout=Owner.GetPower<SaveMePower>()!;
                var skill=await Add<DefendPippi>();
                Yes("No immediate lockout",lockout.ShouldPlay(skill,default));
                await lockout.BeforeSideTurnStart(_context,CombatSide.Player,[Owner],Combat);
                Yes("Next turn skills disabled",!lockout.ShouldPlay(skill,default));
                await lockout.AfterSideTurnEnd(_context,CombatSide.Player,[Owner]);
                Yes("Debuff expires",!Owner.HasPower<SaveMePower>());
                return;
            }
            var injury=await Add<Wound>();
            var curse=await Add<MegaCrit.Sts2.Core.Models.Cards.AscendersBane>();
            await Play<MapEditor>();
            Yes("Status and curse converted",!State.Hand.Cards.Contains(injury)&&!State.Hand.Cards.Contains(curse)&&State.Hand.Cards.OfType<BeatmapCard>().Count()==2);
            await EmptyHand();
            var attack=await Add<StrikePippi>(PileType.Exhaust);
            var exhaustedSong=await Add<Circles>(PileType.Exhaust);
            await Play<SongSelect>();
            Yes("Select exhausted beatmap",exhaustedSong.Pile?.Type==PileType.Hand);
            choices.Preferred=attack;
            await Play<SkipIntro>();
            Yes("Choose exhausted attack",attack.Pile?.Type==PileType.Hand);
            await EmptyHand();
            var keep=await Add<DefendPippi>();
            var burn=await Add<StrikePippi>();
            choices.Count=2;
            await Play<DeleteBeatmap>(true);
            Yes("Two exhaust and one draw",burn.Pile?.Type==PileType.Exhaust&&keep.Pile?.Type==PileType.Exhaust&&State.Hand.Cards.Count==1);
            await EmptyHand();
            var wound1=await Add<Wound>(PileType.Discard);
            var wound2=await Add<Wound>(PileType.Draw);
            await Play<SidetrackedDay>(true);
            Yes("Sidetracked exhausts from both piles",wound1.Pile?.Type==PileType.Exhaust&&wound2.Pile?.Type==PileType.Exhaust);
            var all=new[]{await Add<Wound>(),await Add<Wound>(PileType.Draw),await Add<Wound>(PileType.Discard)};
            await Play<KiaiTime>();
            Yes("Kiai exhausts every status",all.All(card=>card.Pile?.Type==PileType.Exhaust));
            await Play<BreakSection>(true);
            Check("Buffer",Owner.GetPowerAmount<BufferPower>(),1);
            Check("Weak",Owner.GetPowerAmount<WeakPower>(),2);
            int before=Owner.Block;
            await Play<MyLove>();
            Yes("My Love block",Owner.Block-before>=4);
        }
    }
}
