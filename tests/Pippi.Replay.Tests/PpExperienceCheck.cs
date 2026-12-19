using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Map;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Nodes.Screens;
using MegaCrit.Sts2.Core.Nodes.Screens.Overlays;
using MegaCrit.Sts2.Core.Rewards;
using MegaCrit.Sts2.Core.Saves;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.ValueProps;
using Pippi.PippiCode.Ancients;
using Pippi.PippiCode.Cards;
using Pippi.PippiCode.Progression.Events;
using Pippi.PippiCode.Powers;

public static partial class ReplayCheck
{
    private static readonly Type GradeWallet=typeof(DanTrial).Assembly.GetType("Pippi.PippiCode.Progression.PpWallet")!;
    private static int LightPpBalance(Player p)=>(int)AccessTools.Method(GradeWallet,"Balance").Invoke(null,[p])!;
    private static string LightPpResult(Player p)=>(string)AccessTools.Method(GradeWallet,"Result").Invoke(null,[p])!;
    private sealed partial class CombatCheck
    {
        internal async Task VerifyPpExperience(string suite,bool light)
        {
            await WaitFor(()=>State.Phase==PlayerTurnPhase.Play,"pp fixture live");
            var manager=RunManager.Instance;
            var run=manager.DebugOnlyGetState()!;
            var room=(CombatRoom)run.CurrentRoom!;
            void Yes(string k,bool v)=>Check(k,v?1:0,1);
            if(suite.EndsWith("-map"))
            {
                var pts=Enumerable.Range(0,run.Map.GetRowCount()).SelectMany(row=>run.Map.GetPointsInRow(row)).ToArray();
                var cur = pts.First(p=>p.coord.row>=2 && p.coord.row+3<run.Map.GetRowCount() && p.Children.Count>0
                    && pts.Any(n=>n.coord.row==p.coord.row+1 && !p.Children.Contains(n))
                    && p.Children.SelectMany(c=>c.Children).Any());
                run.ClearVisitedMapCoordsDebug(); run.AddVisitedMapCoord(cur.coord);
                Yes("route origin inserted",run.CurrentMapPoint==cur);
                var a=cur.Children.First(c=>c.Children.Count!=0); var b=a.Children.First();
                var far=pts.First(p=>p.coord.row==cur.coord.row+3);
                var other=pts.First(n=>n.coord.row==cur.coord.row+1&&!cur.Children.Contains(n));
                foreach(var node in pts.Where(p=>p.coord.row>cur.coord.row)) node.PointType=MapPointType.Monster;
                other.PointType=far.PointType=MapPointType.Unknown;
                async Task<PreviewTrack> Event()
                {
                    var ev=(PreviewTrack)ModelDb.Event<PreviewTrack>().ToMutable();
                    await ev.BeginEvent(player,null,false);
                    return ev;
                }
                var canonical=ModelDb.Event<PreviewTrack>();
                var avail=AccessTools.Method(typeof(PreviewTrack),"Available");
                MapPoint[] Candidates()=>((IEnumerable<MapPoint>)avail.Invoke(null,[run,!light])!).ToArray();
                string[] Keys(PreviewTrack e)=>e.CurrentOptions.Select(opt=>opt.TextKey).ToArray();
                bool key(string v,string suffix)=>v.Contains(suffix,StringComparison.Ordinal);
                if(!light)
                {
                    Yes("Normal all future paths offered",Candidates().Contains(other)&&Candidates().Contains(far)&&canonical.IsAllowed(run));
                    var normal=Keys(await Event());
                    Yes("Normal original options unchanged",normal.Length==2&&normal.Any(v=>key(v,"SPREAD"))&&normal.Any(v=>key(v,"MONEY")));
                    return;
                }
                Check("unreachable and layer three excluded",Candidates().Length,0); Yes("no event without candidates",!canonical.IsAllowed(run));
                a.PointType=MapPointType.Unknown;
                Yes("only reachable A",Candidates().SequenceEqual(new[]{a})&&canonical.IsAllowed(run));
                var one=Keys(await Event());Yes("one = free + leave; no paid action",one.Length==2&&one.Any(v=>key(v,"NEAR"))&&one.Any(v=>key(v,"LEAVE")));
                b.PointType=MapPointType.Unknown;
                if(player.Gold<20) await PlayerCmd.GainGold(20,player);
                var two=Keys(await Event());
                Check("two paid directions",two.Count(v=>key(v,"LISTEN")),2);
                Yes("paid and free use same filtered set",two.Any(v=>v.EndsWith($"{a.coord.row}_{a.coord.col}"))&&two.Any(v=>v.EndsWith($"{b.coord.row}_{b.coord.col}"))&&Candidates().SequenceEqual(new[]{a,b}));
                var em=typeof(PreviewTrack).Assembly.GetType("Pippi.PippiCode.Progression.Events.RoomEventMap")!;
                void Reveal(MapPoint p)=>AccessTools.Method(em,"Reveal").Invoke(null,[run,p,RoomType.Monster,false]);
                Reveal(a); Yes("heard node cannot reappear",Candidates().SequenceEqual(new[]{b})&&Keys(await Event()).Length==2);
                Reveal(b); Yes("all heard suppresses event",!canonical.IsAllowed(run)&&Candidates().Length==0);
                return;
            }
            if(suite.EndsWith("-legacy"))
            {
                // Use an actual won room to build the legacy save shape. Fully
                // rebind the run's seats and reward synchronizer via the native
                // load path, not CombatRoom.EnterInternal on detached players.
                int floorBalance=LightPpBalance(player);
                await CreatureCmd.Kill(Combat.Enemies.Where(e=>e.IsAlive).ToArray(),force:true);
                await CombatManager.Instance.CheckWinCondition();
                await WaitFor(()=>room.IsPreFinished&&LightPpBalance(player)>floorBalance&&
                    NOverlayStack.Instance?.Peek() is NRewardsScreen,"native won room and rewards");
                if(run.CurrentMapCoord is null)
                {
                    var coord=Enumerable.Range(0,run.Map.GetRowCount()).SelectMany(run.Map.GetPointsInRow)
                        .First(point=>point.PointType==MapPointType.Monster).coord;
                    run.AddVisitedMapCoord(coord);
                }
                var saved=manager.ToSave(room);var snapshot=room.ToSerializable();
                var t=typeof(DanTrial).Assembly.GetType("Pippi.PippiCode.Progression.PpCombatReward")!;
                var kind=(RewardType)AccessTools.Field(t,"PerformancePoints").GetValue(null)!;
                snapshot.ExtraRewards[player.NetId]=[new(){RewardType=kind,GoldAmount=37,OptionCount=3}]; // legacy B
                saved.PreFinishedRoom=snapshot;
                var detached=RunState.FromSerializable(saved);
                var detachedPlayer=detached.Players.Single();
                Yes("genuine v1.2.1 format restores one pending extra",
                    CombatRoom.FromSerializable(snapshot,detached).ExtraRewards[detachedPlayer].Single().GetType().Name=="PpCombatReward");
                int before=LightPpBalance(detachedPlayer);
                async Task<(RunState Run, CombatRoom Room)> Reload(SerializableRun save,string stage)
                {
                    manager.CleanUp();
                    var reloaded=RunState.FromSerializable(save);
                    await manager.SetUpSavedSingleplayer(reloaded,save);
                    await NGame.Instance!.LoadRun(reloaded,save.PreFinishedRoom);
                    await WaitFor(()=>NOverlayStack.Instance?.Peek() is NRewardsScreen,stage+" native rewards");
                    var panel=(NRewardsScreen)NOverlayStack.Instance!.Peek()!;
                    var rewards=((RewardsSet)AccessTools.Field(typeof(NRewardsScreen),"_rewardsSet").GetValue(panel)!).Rewards;
                    Yes(stage+" native ordinary rewards still shown",
                        rewards.OfType<CardReward>().Any()&&rewards.OfType<GoldReward>().Any());
                    Yes(stage+" no manually claimable pp",!rewards.Any(x=>x.GetType().Name=="PpCombatReward"));
                    Yes(stage+" native loaded seats registered",ReferenceEquals(manager.DebugOnlyGetState(),reloaded));
                    return (reloaded,(CombatRoom)reloaded.CurrentRoom!);
                }
                var (restored,legacy)=await Reload(saved,"legacy");
                var p=restored.Players.Single();
                Check("old pending pp credited on native room re-entry",LightPpBalance(p)-before,37);
                Yes("restored room cannot settle again",!(bool)AccessTools.Method(GradeWallet,"TryStartSettlement").Invoke(null,[p,legacy])!);
                var (restoredAgain,_)=await Reload(manager.ToSave(legacy),"migrated");
                Check("re-entered post-migration save cannot double pay",LightPpBalance(restoredAgain.Players.Single())-before,37);
                return;
            }
            if(suite.EndsWith("-mixed"))
            {
                var ally=Combat.Players.Single(p=>p!=player); // Ironclad, no Pippi top bar
                AccessTools.Method(GradeWallet,"ActivateBlueZenith").Invoke(null,[ally]);
                int me=LightPpBalance(player), them=LightPpBalance(ally);
                await CreatureCmd.Kill(Combat.Enemies.Where(e=>e.IsAlive).ToArray(),force:true);
                await CombatManager.Instance.CheckWinCondition();
                await WaitFor(()=>room.IsPreFinished,"mixed party won");
                Check("Light Pippi still auto-credited in mixed party",LightPpBalance(player)-me,42);
                Check("other character does not auto-credit",LightPpBalance(ally)-them,0);
                Yes("non-Pippi cross-class Zenith keeps its original clickable reward",
                    room.ExtraRewards.TryGetValue(ally,out var rows)&&rows.Single(r=>r.GetType().Name=="PpCombatReward").ToSerializable().GoldAmount is 7 or 27 or 72);
                return;
            }
            if(suite.EndsWith("-pair"))
            {
                var other=Combat.Players.Single(p=>p!=player);
                await RelicCmd.Obtain<DanTrial>(player);
                var ballot=(LocString)AccessTools.Method(typeof(DanTrial),"VoteDetails").Invoke(null,[run,new[]{player.GetRelic<DanTrial>()!}])!;
                var text=ballot.GetFormattedText();ReportLine("PAIR VOTE "+text.Replace('\n',' '));
                var ss=text.Split('\n');
                Yes("actual two-seat ballot shows both multipliers per player",ss.Any(l=>(l.Contains("P1")||l.Contains("1P"))&&l.Split("×2").Length==3)&&ss.Any(l=>(l.Contains("P2")||l.Contains("2P"))&&l.Split("×1").Length==3));
                await CreatureCmd.SetCurrentHp(other.Creature,other.Creature.CurrentHp-10);
                int first=LightPpBalance(player), second=LightPpBalance(other);
                await CreatureCmd.Kill(Combat.Enemies.Where(e=>e.IsAlive).ToArray(),force:true);
                await CombatManager.Instance.CheckWinCondition();
                await WaitFor(()=>LightPpBalance(player)>first&&LightPpBalance(other)>second,"both auto credited");
                Check("seat 1 unhurt SS payout",LightPpBalance(player)-first,42);
                Check("seat 2 actual own B payout",LightPpBalance(other)-second,18);
                Yes("no client claim row for either",!room.ExtraRewards.Values.SelectMany(q=>q).Any(x=>x.GetType().Name=="PpCombatReward"));
                Yes("repeat settlement forbidden",!(bool)AccessTools.Method(GradeWallet,"TryStartSettlement").Invoke(null,[player,room])!);
                var reload=RunState.FromSerializable(manager.ToSave(room));
                foreach(var p in run.Players)
                {
                    var saved=reload.Players.Single(x=>x.NetId==p.NetId);
                    Check("saved wallet "+p.NetId,LightPpBalance(saved),LightPpBalance(p));
                    Yes("saved grade "+p.NetId,LightPpResult(saved)==LightPpResult(p));
                }
                return;
            }
            if (!light && suite.EndsWith("-silver", StringComparison.Ordinal))
            {
                await CreatureCmd.GainMaxHp(Enemy,1000);
                await CreatureCmd.Heal(Enemy,1000);
                await PowerCmd.Apply<BpmPower>(_context,Owner,200,Owner,null);
                await Play<HiddenMod>();
                await Play<FlashlightMod>();
                await CreatureCmd.Kill(Combat.Enemies.Where(e=>e.IsAlive).ToArray(),force:true);
                await CombatManager.Instance.CheckWinCondition();
                await WaitFor(()=>room.IsPreFinished,"Normal silver reward row");
                var reward=room.ExtraRewards[player].Single(x=>x.GetType().Name=="PpCombatReward");
                Check("Normal silver leaves monster reward formula unchanged",reward.ToSerializable().GoldAmount,150);
                return;
            }
            var tree=(SceneTree)Engine.GetMainLoop();
            var row=(HBoxContainer)tree.Root.FindChild("PippiPpWallet",true,false)!;
            var label=row.GetNode<Label>("PpBalance");
            var badge=row.GetNode<TextureRect>("GradeBadge");
            var amount=row.GetNode<Label>("PpPayout");
            bool Shows(string value,int points) => badge.Visible && amount.Visible &&
                badge.Texture?.ResourcePath == $"res://Pippi/images/ui/pp_grade_{value.ToLowerInvariant()}.png" &&
                amount.Text == $"+{points} pp";
            async Task Grade(string value,int points)
            {
                await WaitFor(()=>Shows(value,points),"HUD "+value+" actual="+label.Text+" "+badge.Texture?.ResourcePath+" "+amount.Text);
                await tree.ToSignal(tree,SceneTree.SignalName.ProcessFrame);
                Yes("balance without duplicate grade "+value,label.Text==$"{LightPpBalance(player)} pp ·");
                // The silver S bitmap is one pixel narrower than the other seven.
                Yes("correct badge aspect "+value,Math.Abs(badge.Texture!.GetWidth()-2*badge.Texture.GetHeight())<=1);
                Yes("badge fits between balance and payout "+value,label.GetGlobalRect().End.X<=badge.GetGlobalRect().Position.X
                    && badge.GetGlobalRect().End.X<=amount.GetGlobalRect().Position.X);
                ReportLine($"HUD {label.Text} [{badge.Texture.ResourcePath}] {amount.Text} width={row.Size.X}");
                if (System.Environment.GetEnvironmentVariable("PIPPI_GRADE_SCREEN") != "1") return;
                for (int i=0;i<6;i++) await tree.ToSignal(tree,SceneTree.SignalName.ProcessFrame);
                using var frame=tree.Root.GetTexture().GetImage();
                var scale=(Vector2)frame.GetSize()/tree.Root.GetVisibleRect().Size;
                var box=row.GetGlobalRect();
                var start=(Vector2I)((box.Position-new Vector2(24,36))*scale);
                var end=(Vector2I)((box.End+new Vector2(24,36))*scale);
                using var crop=frame.GetRegion(new Rect2I(start,end-start).Intersection(new Rect2I(Vector2I.Zero,frame.GetSize())));
                string dir=Path.GetDirectoryName(Report!)!;
                Yes("native HUD frame "+value,crop.SavePng(Path.Combine(dir,"pp-"+value+".png"))==Error.Ok);
                if (value=="A") Yes("full top bar frame",frame.SavePng(Path.Combine(dir,"pp-full.png"))==Error.Ok);
            }
            if (light && suite.EndsWith("-badges"))
            {
                AccessTools.Method(GradeWallet,"Refund").Invoke(null,[player,48]);
                await CreatureCmd.SetCurrentHp(Owner,Owner.CurrentHp-1);
                await WaitFor(()=>Shows("A",24) && amount.SelfModulate.G>=.99f,"stable live A");
                await Grade("A",24);
                Check("live A preview leaves the wallet alone",LightPpBalance(player),48);
                return;
            }
            if (!light && suite.EndsWith("-badges"))
            {
                Yes("no previous result hides the badge and payout",!badge.Visible && !amount.Visible);
                AccessTools.Method(GradeWallet,"Refund").Invoke(null,[player,24]);
                void Award(string grade) => AccessTools.Method(GradeWallet,"Award").Invoke(null,
                    [player,Activator.CreateInstance(ModType("Progression.PpResult"),grade,24)]);
                foreach (var grade in new[]{"A","B","C","D","S","SS","SH","SSH"})
                {
                    Award(grade);
                    await Grade(grade,24);
                    Yes("saved result still carries the grade "+grade,LightPpResult(player)==grade+"  +24 pp");
                }
                Award("Blue Zenith");
                Yes("non-grade payout stays readable",!badge.Visible && !amount.Visible && label.Text.Contains("Blue Zenith +24 pp"));
                return;
            }
            await Grade("SS",42);
            string tip = row.TooltipText;
            Yes("Each grade has an explicit translated threshold",
                new[] {"SS","S","A","B","C","D"}.All(grade=>tip.Contains(grade+":") || tip.Contains(grade+"："))
                && tip.Contains("30") && tip.Contains("19") && !tip.Contains("PIPPI_PP"));
            Yes("Hover explains both silver grade forms and both triggering mods",
                tip.Contains("SSH") && tip.Contains("SH") &&
                tip.Contains("5%") && (tip.Contains("Hidden") && tip.Contains("Flashlight") || tip.Contains("HD") && tip.Contains("FL")));
            var perfect=await Add<PerfectMod>();
            var desc=perfect.GetDescriptionForPile(PileType.Hand,null);
            Yes("Perfect keeps SS / SSH and removes the redundant grade explanation",
                desc.Contains("SS") && desc.Contains("SSH") && !desc.Contains('5'));
            await Play<HiddenMod>();await Grade("SSH",44);
            Yes("silver badge visible",Shows("SSH",44));
            if (suite.EndsWith("-silver", StringComparison.Ordinal))
            {
                await CreatureCmd.GainMaxHp(Enemy,1000);
                await CreatureCmd.Heal(Enemy,1000);
                await PowerCmd.Apply<BpmPower>(_context,Owner,200,Owner,null);
                await Play<FlashlightMod>();
                await Grade("SSH",44);
                AccessTools.Method(GradeWallet,"ActivateBlueZenith").Invoke(null,[player]);
                int balance = LightPpBalance(player);
                await CreatureCmd.Kill(Combat.Enemies.Where(e=>e.IsAlive).ToArray(),force:true);
                await CombatManager.Instance.CheckWinCondition();
                await WaitFor(()=>room.IsPreFinished,"silver settlement");
                int earned = LightPpBalance(player)-balance;
                Yes("HD and FL share one 5% bonus; Zenith award unmodified",earned-44 is 7 or 27 or 72);
                await Grade("SSH",earned);
                return;
            }
            while(Combat.RoundNumber<5)
            { await CreatureCmd.GainBlock(Owner,500,ValueProp.Unpowered,null);await AdvanceBalance(); }
            await Grade("SSH",44);
            // RoundNumber advances before phase Play; a full turn wait can end
            // after the 1.15s pulse, especially at Engine.TimeScale=4.
            bool dropPulseSeen=false;
            void SampleDropPulse()
            {
                var tint=label.SelfModulate;
                if(Shows("SH",33) && tint.G<.95f && tint.B<.95f && amount.SelfModulate.G<.95f)
                    dropPulseSeen=true;
            }
            tree.ProcessFrame+=SampleDropPulse;
            try
            {
                await CreatureCmd.GainBlock(Owner,500,ValueProp.Unpowered,null);await AdvanceBalance();
                await Grade("SH",33);
                SampleDropPulse();
            }
            finally {tree.ProcessFrame-=SampleDropPulse;}
            Yes("grade drop visibly tints the label during turn transition",dropPulseSeen);
            var source=run.Rng.CombatCardGeneration;
            var counter=AccessTools.Field(source.GetType(),"_counter");
            int Before()=>Convert.ToInt32(counter.GetValue(source));
            AccessTools.Method(GradeWallet,"ActivateBlueZenith").Invoke(null,[player]);
            var beforeRandom=Before(); await tree.ToSignal(tree.CreateTimer(1.1),SceneTreeTimer.SignalName.Timeout);
            Check("preview does not roll Blue Zenith",Before(),beforeRandom);
            var hp=Owner.CurrentHp;
            await CreatureCmd.SetCurrentHp(Owner,hp-1);await Grade("A",24);
            await CreatureCmd.Heal(Owner,1);await Grade("A",24);
            Yes("heal does not restore grade",Shows("A",24));
            await CreatureCmd.SetCurrentHp(Owner,Owner.CurrentHp-9);await Grade("B",18);
            await CreatureCmd.SetCurrentHp(Owner,Owner.CurrentHp-10);await Grade("C",12);
            await CreatureCmd.SetCurrentHp(Owner,Owner.CurrentHp-10);await Grade("D",8);
            int bal=LightPpBalance(player);await CreatureCmd.Kill(Combat.Enemies.Where(e=>e.IsAlive).ToArray(),force:true);await CombatManager.Instance.CheckWinCondition();
            await WaitFor(()=>LightPpBalance(player)>bal,"auto-credit with Zenith");
            int payout=LightPpBalance(player)-bal;Yes("exact grade plus one Zenith roll",payout-8 is 7 or 27 or 72);
            await Grade("D",payout);
            Yes("post-victory shows actual instead of estimate",LightPpResult(player).Contains($"+{payout} pp")&&!row.TooltipText.Contains("19"));
            Yes("no pp row to bypass",!room.ExtraRewards.Values.SelectMany(q=>q).Any(x=>x.GetType().Name=="PpCombatReward"));
        }
    }
}
