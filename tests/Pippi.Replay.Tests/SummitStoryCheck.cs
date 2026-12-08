using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Map;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Acts;
using MegaCrit.Sts2.Core.Models.Cards;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Nodes.Vfx;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Saves;
using MegaCrit.Sts2.Core.Unlocks;
using MegaCrit.Sts2.Core.ValueProps;
using Pippi.PippiCode.Act4;
using Pippi.PippiCode.Cards;
using Pippi.PippiCode.Powers;
using Pippi.PippiCode.Relics;
using PippiCharacter=Pippi.PippiCode.Character.Pippi;

public static partial class ReplayCheck
{
    private static async Task VerifySummitStory(NGame game, bool auto)
    {
        var tree=(SceneTree)Engine.GetMainLoop();
        var manager=RunManager.Instance;
        var frames=System.Environment.GetEnvironmentVariable("PIPPI_ACT4_FRAME_DIR");
        async Task Capture(string name)
        {
            if(string.IsNullOrEmpty(frames))return;
            Directory.CreateDirectory(frames);
            await tree.ToSignal(tree.CreateTimer(.38),SceneTreeTimer.SignalName.Timeout);
            await tree.ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
            using var image=tree.Root.GetTexture().GetImage();
            if(image.SavePng(Path.Combine(frames,name+".png"))!=Error.Ok)throw new IOException("Could not save "+name);
        }
        void Yes(string name,bool value)=>Check(name,value?1:0,1);
        string Text(string key)=>new LocString("events",key).GetFormattedText();
        var player=Player.CreateForNewRun<PippiCharacter>(UnlockState.all,1);
        SaveManager.Instance.Progress.MarkFtueAsComplete("map_select_ftue");
        var run=await game.StartNewSingleplayerRun(player,true,[ModelDb.Act<Overgrowth>(),ModelDb.Act<Hive>(),ModelDb.Act<Glory>()],
            [],"PPYSTORY",GameMode.Standard,false,10,null);
        await manager.EnterAct(2,false);
        await manager.EnterNextAct();
        await WaitFor(FourthOptionVisible,"first summit page");
        var sync=manager.EventSynchronizer;
        var resolve=AccessTools.Method(AccessTools.Inner(ModType("Act4.PpySkip"),"Resolve"),"Prefix");
        int badVotes=0,total=0;
        for(int size=1;size<=4;size++)
        for(int mask=0;mask<(1<<size);mask++){
            var votes=Enumerable.Range(0,size).Select(i=>(uint?)((mask>>i)&1)).ToList();
            resolve.Invoke(null,[sync,votes]);
            if(votes.Any(v=>v!=(mask==(1<<size)-1?1u:0u)))badVotes++;
            total++;
        }
        Check("All votes must agree to skip",badVotes,0);
        Check("Vote combinations",total,30);
        for(int i=0;i<6;i++){
            var line=Text("PIPPI-PPY_BEFORE_FOURTH_ACT.dialogue."+i);
            await WaitFor(()=>ContainsBubble(tree,line),"summit line "+i);
            var button=NEventRoom.Instance!.Layout!.GetNode<TextureButton>("PippiSkip");
            Yes("Skip visibility on line "+i,button.IsVisibleInTree()==(i<5));
            if(i==5)break;
            if(i==0){
                var rect=button.GetGlobalRect();
                var screen=button.GetViewportRect();
                ReportLine($"Skip {rect} viewport {screen}");
                Yes("Lower right skip",Math.Abs(rect.End.X-screen.End.X)<2 && Math.Abs(rect.End.Y-screen.End.Y)<2);
                Yes("Native image and click mask",button.TextureNormal!=null && button.TextureClickMask!=null);
            }
            if(i==0)await Capture("summit");
            if(auto && i==2){
                if(string.IsNullOrEmpty(frames))button.EmitSignal(BaseButton.SignalName.Pressed);
                else {
                    await Capture("before-skip");
                    var viewport=button.GetViewport();
                    Vector2 point=button.GetGlobalRect().Position + button.Size*new Vector2(.77f,.78f);
                    viewport.PushInput(new InputEventMouseMotion{Position=point,GlobalPosition=point},true);
                    foreach(bool down in new[]{true,false}){
                        await tree.ToSignal(tree,SceneTree.SignalName.ProcessFrame);
                        viewport.PushInput(new InputEventMouseButton{ButtonIndex=MouseButton.Left,Pressed=down,Position=point,GlobalPosition=point},true);
                    }
                }
                break;
            }
            await ChooseFourth(0);
        }
        await WaitFor(()=>run.Act is PippiFourthAct && run.CurrentRoom is MapRoom,"automatic fourth-act transition");
        Check("Fourth act inserted exactly once",run.Acts.Count,4);
        var spoken=new List<string>();
        void Record(Node n){
            if(n is NSpeechBubbleVfx b && AccessTools.Field(typeof(NSpeechBubbleVfx),"_text").GetValue(b) is string text)
            {
                spoken.Add(text);
                ReportLine("Bubble "+text);
                if(text==Text("PIPPI_PPY."+(auto?"AUTO.1":"CLEAN.1"))) _=Capture("farewell");
            }
        }
        tree.NodeAdded+=Record;
        try{
            await manager.EnterRoomDebug(RoomType.Boss,MapPointType.Boss,ModelDb.Encounter<PpyEncounter>().ToMutable(),false);
            await WaitFor(()=>CombatManager.Instance.IsInProgress && player.PlayerCombatState?.Phase==PlayerTurnPhase.Play,"ppy player turn");
            var fixture=new CombatCheck(player,new Choices());
            await fixture.VerifyPpyLines(auto);
            string[] pair=auto?["AUTO.0","AUTO.1"]:["CLEAN.0","CLEAN.1"];
            foreach(string key in pair)Yes("Shown farewell "+key,spoken.Contains(Text("PIPPI_PPY."+key)));
            Check("No extra default farewell",spoken.Count(s=>s==Text("PIPPI_PPY.DEFEAT")),0);
            ReportLine("Spoken "+string.Join(" / ",spoken));
        }finally{tree.NodeAdded-=Record;}
    }

    private sealed partial class CombatCheck
    {
        internal async Task VerifyPpyLines(bool auto)
        {
            var ppy=(Ppy)Enemy.Monster!;
            var type=ModType("Act4.PpyBanter");
            var live=AccessTools.Property(typeof(Ppy),"Banter").GetValue(ppy)!;
            object Fresh()=>Activator.CreateInstance(type,[ppy])!;
            void Call(object obj,string method,params object[] args)=>AccessTools.Method(type,method).Invoke(obj,args);
            string Ending(object obj){
                var result=((Creature?,string))AccessTools.Method(type,"Finish").Invoke(obj,[null])!;
                return result.Item2;
            }
            void Expect(string key,object obj){
                var got=Ending(obj);
                if(got!=key)ReportLine("Actual ending "+got);
                Check("Ending "+key,got==key?1:0,1);
            }
            await EmptyHand();
            SetReviewedCombo(0);
            Expect("CLEAN",Fresh());
            var ordinary=Fresh();Call(ordinary,"LostHp");Expect("DEFAULT",ordinary);
            SetReviewedCombo(727);Expect("WYSI",Fresh());SetReviewedCombo(0);
            SetChallenges((RunState)player.RunState,64);Expect("WHITE",Fresh());SetChallenges((RunState)player.RunState,0);
            await RelicCmd.Obtain<Peppy>(player);
            var relic=Fresh();Call(relic,"LostHp");Expect("PEPPY",relic);
            if(auto){
                int hp=Owner.CurrentHp;
                await CreatureCmd.SetCurrentHp(Owner,1);
                var one=Fresh();Call(one,"Start");Expect("ONE",one);
                await CreatureCmd.Heal(Owner,hp);
                Check("Healing does not restore a flawless run",(bool)AccessTools.Field(type,"_lostHp").GetValue(live)!?1:0,1);
                var dummy=await Add<StrikePippi>();
                for(int i=0;i<110;i++)Call(live,"Played",dummy);
                Call(live,"Banned");Call(live,"Banned");
                await CreatureCmd.GainBlock(Enemy,1000,ValueProp.Unpowered,null);
                await Play<PenPry>();
                SetReviewedCombo(9999);
                await Play<Composure>();
                if(Owner.Block>0)await CreatureCmd.LoseBlock(_context,Owner,Owner.Block,null);
                var attack=AccessTools.Method(typeof(Ppy),"Attack");
                async Task Heavy()=>await (Task)attack.Invoke(ppy,[Array.Empty<Creature>(),80m,1,true,null])!;
                await PowerCmd.Apply<IntangiblePower>(_context,Owner,1,Owner,null);
                await Heavy();
                await PowerCmd.Remove<IntangiblePower>(Owner);
                await PowerCmd.Apply<UnforgivingShellPower>(_context,Owner,1,Owner,null,silent:true);
                await Heavy();
                var said=(HashSet<string>)AccessTools.Field(type,"_said").GetValue(live)!;
                ReportLine("Triggered "+string.Join(", ",said));
                foreach(string name in new[]{"FIFTY","HUNDRED","BAN","PRY","COMBO","INTANGIBLE","SHELL"})
                    Check("Once-only trigger "+name,said.Contains(name)?1:0,1);
                SetReviewedCombo(0);
                await EmptyHand();
            }
            AccessTools.Property(typeof(Ppy),"Phase").SetValue(ppy,3);
            AccessTools.Property(typeof(Ppy),"PhaseActed").SetValue(ppy,true);
            if(Enemy.Block>0)await CreatureCmd.LoseBlock(_context,Enemy,Enemy.Block,null);
            await CreatureCmd.SetCurrentHp(Enemy,1);
            var strike=await Add<StrikeIronclad>();
            strike.DynamicVars.Damage.BaseValue=10000;
            await PlayerCmd.GainEnergy(9,player);
            var target=Enemy;
            var finisher=auto ? await Add<AutoMod>() : strike;
            if(!finisher.TryManualPlay(auto ? null : target)) throw new InvalidOperationException("Could not queue the finishing play");
            await WaitFor(()=>Plays(finisher)>0,"finishing play started");
            await WaitFor(()=>!CombatManager.Instance.IsInProgress,"ppy farewell and victory");
        }
    }
}
