using MegaCrit.Sts2.Core.Models.Cards;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Combat.History.Entries;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Nodes.Combat;
using Pippi.PippiCode.Character;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Map;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Acts;
using MegaCrit.Sts2.Core.Models.Characters;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Nodes.Audio;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Saves;
using MegaCrit.Sts2.Core.Settings;
using MegaCrit.Sts2.Core.Unlocks;
using MegaCrit.Sts2.Core.ValueProps;
using Pippi.PippiCode.Cards;
using Pippi.PippiCode.Monsters;
using PippiCharacter = Pippi.PippiCode.Character.Pippi;

public static partial class ReplayCheck
{
    // The recorder reads resource paths across rooms. Keep those managed
    // wrappers alive while the native cache shares their streams.
    private static readonly HashSet<AudioStream> RattleRecordedStreams = new();
    private static void RattlePools<T>(GameMode mode,bool pippi,bool custom) where T:ActModel
    {
        var act=ModelDb.Act<T>().ToMutable();
        var p=pippi?Player.CreateForNewRun<PippiCharacter>(UnlockState.all,1):Player.CreateForNewRun<Ironclad>(UnlockState.all,1);
        var run=RunState.CreateForNewRun([p],[act,ModelDb.Act<Hive>().ToMutable(),ModelDb.Act<Glory>().ToMutable()],
            [],mode,custom,0,"RATTLEPOOL");
        act.GenerateRooms(run);
        var rooms=act.GetRoomsDebug();
        bool eligible=pippi&&!custom;
        string tag=$"{typeof(T).Name} {mode} pippi={pippi} custom={custom}";
        Check(tag+" elite slot",rooms.eliteEncounters.OfType<RattleOniFight>().Any()?1:0,eligible?1:0);
        Check(tag+" no normal slot",rooms.normalEncounters.OfType<RattleOniFight>().Count(),0);
        Check(tag+" room save round trip",rooms.eliteEncounters.Select(x=>x.Id).SequenceEqual(
            ActModel.FromSave(act.ToSave()).GetRoomsDebug().eliteEncounters.Select(x=>x.Id))?1:0,1);
    }

    // Our faux remote seat gets native actions but has no remote card-intent
    // widget in the single-player UI. Don't animate that nonexistent widget.
    private static bool RenderRattleProbeQueue(GameAction action) =>
        action is not PlayCardAction play || LocalContext.IsMe(play.Player);

    private static async Task VerifyRattleDrain(Player player, bool duo, bool settle, bool white)
    {
        var manager = RunManager.Instance;
        await manager.EnterRoomDebug(RoomType.Elite, MapPointType.Elite, ModelDb.Encounter<RattleOniFight>().ToMutable(), false);
        await WaitFor(() => player.PlayerCombatState?.Phase == PlayerTurnPhase.Play, "drain encounter active");
        var me = player.Creature;
        var combat = me.CombatState!;
        var enemy = combat.Enemies.Single();
        var monster = (RattleOni)enemy.Monster!;
        var node = enemy.GetCreatureNode()!;
        var body = node.Visuals.GetNode<Node2D>("%Visuals");
        var ctx = new ThrowingPlayerChoiceContext();
        var tree = (SceneTree)Engine.GetMainLoop();
        await CreatureCmd.GainMaxHp(enemy,1000);
        await CreatureCmd.Heal(enemy,1000);
        foreach (var seat in combat.Players)
        {
            await CardPileCmd.Add(seat.PlayerCombatState!.Hand.Cards.ToArray(),PileType.Discard);
            await PlayerCmd.GainEnergy(30,seat);
        }
        Check("Native seats", combat.Players.Count, duo ? 2 : 1);
        int Goal() => body.Get("goal").AsInt32();
        int Pins() => Goal() - body.Get("remaining").AsInt32();
        int Strength() => enemy.GetPowerAmount<StrengthPower>();
        int[] Intents(bool extra = false)
        {
            var result = extra
                ? AccessTools.Method(ModType("Difficulty.PippiTempoCombat"),"ForecastFor").Invoke(null,[monster.NextMove,enemy])
                : AccessTools.Method(typeof(RattleOni),"DisplayIntents").Invoke(monster,[monster.NextMove]);
            return ((IReadOnlyList<AbstractIntent>)result!).OfType<AttackIntent>().Select(intent => intent.GetTotalDamage([me],enemy)).ToArray();
        }
        var language = LocManager.Instance.Language;
        string description = enemy.GetPower<AlternatingBeatsPower>()!.Description.GetFormattedText();
        Check("Localized untie rule", (language == "zhs" ? description.Contains("松绑时，恢复因此失去的") :
            description.Contains("When untied, he regains")) ? 1 : 0, 1);
        async Task PlaySeat<T>(Player seat, bool replay=false, bool auto=false) where T : CardModel
        {
            var card = combat.CreateCard<T>(seat);
            card.BaseReplayCount=replay?1:0;
            await CardPileCmd.AddGeneratedCardToCombat(card,PileType.Hand,seat);
            var target = card.TargetType == TargetType.AnyEnemy ? enemy : null;
            if (auto)
            {
                await CardCmd.AutoPlay(ctx,card,target);
                return;
            }
            var action = new PlayCardAction(card,target);
            manager.ActionQueueSynchronizer.RequestEnqueue(action);
            await WaitFor(() => action.State.ToString() is "Finished" or "Canceled","native manual card");
            Check(typeof(T).Name + " manually played by seat " + seat.NetId,action.State.ToString()=="Finished"?1:0,1);
            await tree.ToSignal(tree,SceneTree.SignalName.ProcessFrame);
        }
        for(int i=0;i<Goal();i++)
        {
            if(i%2==0) await PlaySeat<StrikePippi>(player);
            else await PlaySeat<DefendPippi>(player);
            Check("No Strength penalty on approach/tying tap",Strength(),0);
        }
        Check("Pin goal is reached",Pins(),Goal());
        int untapped = Intents().Sum();
        var aim = AccessTools.Method(typeof(RattleOni),"Aim")!;
        bool nextIsAttack = Goal() % 2 == 0;
        CardType firstColor = nextIsAttack ? CardType.Attack : CardType.Skill;
        CardType otherColor = nextIsAttack ? CardType.Skill : CardType.Attack;
        aim.Invoke(monster,[firstColor]);
        Check("Hover predicts minus 1 against an already-tied monster",Intents().Sum(),untapped-1);
        Check("Hover does not apply actual Strength",Strength(),0);
        aim.Invoke(monster,[null]);
        await PlaySeat<StrikePippi>(player,auto:true);
        Check("Autoplay doesn't drain Strength",Strength(),0);
        Check("Autoplay doesn't break the knot",Pins(),Goal());

        async Task NextColor(bool replay = false)
        {
            if (nextIsAttack) await PlaySeat<StrikePippi>(player,replay:replay);
            else await PlaySeat<DefendPippi>(player,replay:replay);
        }
        async Task OtherColor()
        {
            if (nextIsAttack) await PlaySeat<DefendPippi>(player);
            else await PlaySeat<StrikePippi>(player);
        }
        async Task<int[]> SettleTurn(string label)
        {
            var expected = Intents(extra:true);
            if (me.Block>0) await CreatureCmd.LoseBlock(ctx,me,me.Block,null);
            int hp=me.CurrentHp;
            int prior=CombatManager.Instance.History.Entries.Count();
            int turn=player.PlayerCombatState!.TurnNumber;
            PlayerCmd.EndTurn(player,canBackOut:false);
            await WaitFor(() => player.PlayerCombatState!.TurnNumber > turn &&
                player.PlayerCombatState.Phase == PlayerTurnPhase.Play, "Rattle turn " + label);
            var dealt=CombatManager.Instance.History.Entries.Skip(prior).OfType<DamageReceivedEntry>()
                .Where(e=>e.Receiver==me && e.Dealer==enemy).Select(e=>e.Result.UnblockedDamage).ToArray();
            Check(label + " real hit total matches forecasts",hp-me.CurrentHp,expected.Sum());
            ReportLine($"{label} intents {string.Join(",",expected)} vs hits {string.Join(",",dealt)}; post-turn Strength {Strength()}");
            return dealt;
        }

        if (duo)
        {
            var ally=combat.Players.Single(p=>p!=player);
            // This is a REAL manual action on a simulated remote seat, not autoplay.
            await PlaySeat<DefendIronclad>(ally);
            Check("Other seat's first manual beat drains shared Strength",Strength(),-1);
            await PlaySeat<StrikePippi>(player);
            Check("Both players contribute to the same loss ledger",Strength(),-2);
            await PlaySeat<DefendIronclad>(ally);
            Check("Other seat unties and restores both players' losses",Strength(),0);
            Check("Other seat breaks shared knot",Pins(),Goal()-1);
            await PlaySeat<DefendPippi>(player);
            Check("Seat 1 re-ties with no new loss",Strength(),0);
            await PlaySeat<StrikeIronclad>(ally);
            Check("A new loss starts afresh",Strength(),-1);
            return;
        }
        if (settle)
        {
            // Keep two ties across actual native enemy turns. With White+DT,
            // the extra action after the finisher must see restored Strength.
            await CreatureCmd.SetMaxHp(me,500);
            await CreatureCmd.Heal(me,500);
            await NextColor();
            Check("First tied tap takes one Strength",Strength(),-1);
            await SettleTurn("Opening");
            Check("Opening doesn't refund a knot that stays tied",Strength(),-1);
            await SettleTurn("Roll");
            Check("Roll doesn't refund a knot that stays tied",Strength(),-1);

            await PlayerCmd.GainEnergy(8,player);
            await NextColor(); // wrong, unbind: enables one extra beat this turn
            Check("Wrong third-turn tap restores prior turn's loss",Strength(),0);
            Check("Wrong third-turn tap unties",Pins(),Goal()-1);
            await OtherColor(); // re-tie, kept extra beat
            Check("Third-turn retie doesn't drain",Strength(),0);
            await NextColor();
            await OtherColor();
            Check("Two fresh losses before the finisher",Strength(),-2);
            Check("Finisher actually tied",Pins(),Goal());
            await PowerCmd.Apply<StrengthPower>(ctx,enemy,3,me,null);
            Check("Unrelated Strength makes the net value +1",Strength(),1);

            var finish = Intents(extra:true);
            Check("Expected finisher + one stored bad beat + optional tempo action",finish.Length,white?3:2);
            aim.Invoke(monster,[firstColor]);
            var nextCorrect = Intents(extra:true);
            Check("Hovered correct tap weakens finishing hit",nextCorrect[0],finish[0]-1);
            Check("Hovered correct tap weakens stored bad beat",nextCorrect[1],finish[1]-1);
            if(white) Check("Post-untie DT attack preview counts refund and retained +2 once",nextCorrect[^1],finish[^1]);
            aim.Invoke(monster,[null]);

            var hits = await SettleTurn("Finisher");
            Check("Each hit lands at its own forecasted Strength",hits.SequenceEqual(finish)?1:0,1);
            Check("Finish restores the two losses and gives +2 above unrelated +3",Strength(),5);
            Check("New cycle opens with no pins",Pins(),0);
            await SettleTurn("Next opening after refund");
            Check("Refund does not apply again",Strength(),5);
            return;
        }

        await NextColor(replay:true);
        Check("Correct manual tap drains once, not on replay",Strength(),-1);
        Check("Post-tap battle intent agrees with hover",Intents().Sum(),untapped-1);
        await PlaySeat<Composure>(player);
        Check("Power doesn't drain Strength",Strength(),-1);
        await PowerCmd.Apply<StrengthPower>(ctx,enemy,4,me,null);
        await PowerCmd.Apply<StrengthPower>(ctx,enemy,-2,me,null);
        Check("External buffs and debuffs apply normally while tied",Strength(),1);
        await OtherColor();
        Check("Second loss tracked even when Strength power reaches zero",Strength(),0);
        await PowerCmd.Apply<ArtifactPower>(ctx,enemy,1,enemy,null);
        aim.Invoke(monster,[firstColor]);
        Check("Artifact cancels hypothetical drain",Intents()[0],untapped);
        aim.Invoke(monster,[null]);
        await NextColor();
        Check("Artifact blocks the next drain",Strength(),0);
        Check("That tap consumed Artifact",enemy.GetPowerAmount<ArtifactPower>(),0);

        aim.Invoke(monster,[firstColor]);
        var restoredIntent = Intents();
        Check("Wrong repeated card predicts the exact +2 restored before the enemy hits",restoredIntent[0],untapped+2);
        Check("Hover did not actually restore",Strength(),0);
        await NextColor();
        Check("Actual wrong tap refunds both real losses, not Artifact-blocked one",Strength(),2);
        Check("Wrong repeat unties",Pins(),Goal()-1);
        Check("Wrong tap forecast agrees with current attacks",Intents().SequenceEqual(restoredIntent)?1:0,1);
        await NextColor();
        Check("Wrong again while untied can't add the same Strength twice",Strength(),2);
        await OtherColor();
        await NextColor();
        Check("Re-tying doesn't drain",Strength(),2);
        Check("Re-tied",Pins(),Goal());
        await OtherColor();
        Check("Next correct beat starts a separate ledger",Strength(),1);
        await SettleTurn("Opening while re-tied");
    }

    private static async Task VerifyRattle(NGame game,bool light,string suite)
    {
        var tree=(SceneTree)Engine.GetMainLoop();
        bool movie=!string.IsNullOrWhiteSpace(Engine.GetWriteMoviePath());
        bool duo = suite == "drain-pair";
        if (duo)
        {
            PrepareChartPair();
            new Harmony("qa.rattle.offline-ui").Patch(AccessTools.Method(typeof(NCardPlayQueue), "OnActionEnqueued"),
                prefix:new HarmonyMethod(typeof(ReplayCheck), nameof(RenderRattleProbeQueue)));
        }
        var player=Player.CreateForNewRun<PippiCharacter>(UnlockState.all,1);
        ActModel act=light?ModelDb.Act<Underdocks>():ModelDb.Act<Overgrowth>();
        IReadOnlyList<ModifierModel> modifiers = duo && light ? [ModelDb.Modifier<PippiLightRules>().ToMutable()] : [];
        var run=await game.StartNewSingleplayerRun(player,false,
            [act,ModelDb.Act<Hive>(),ModelDb.Act<Glory>()],modifiers,"RATTLEONI",GameMode.Standard,false,0,null);
        if (suite is "drain" or "drain-pair" or "untie-cycle" or "untie-white-cycle")
        {
            Check("Correct native mode marker", run.Modifiers.Any(modifier => modifier is PippiLightRules) ? 1 : 0, light ? 1 : 0);
            bool white = suite == "untie-white-cycle";
            if (white) SetChallenges(run,64|2);
            await VerifyRattleDrain(player, duo, suite.Contains("cycle"), white);
            return;
        }
        var me=player.Creature;
        var ctx=new ThrowingPlayerChoiceContext();
        SaveManager.Instance.PrefsSave.FastMode=FastModeType.Normal;
        ModType("Settings.PippiAudioSettings").GetProperty("FastSolo")!.SetValue(null,!movie);
        Engine.TimeScale=movie?1:2.5;
        if (movie)
        {
            if (AudioServer.GetDriverName()!="Dummy") throw new InvalidOperationException("File output only");
            Engine.GetSingleton("FmodServer").Call("mute_all_events");
            tree.ProcessFrame+=()=>{
                if(AudioServer.GetDriverName()!="Dummy" || string.IsNullOrEmpty(Engine.GetWriteMoviePath()))return;
                if(AudioServer.IsBusMute(0)) AudioServer.SetBusMute(0,false);
                if(AudioServer.GetBusVolumeDb(0)!=0) AudioServer.SetBusVolumeDb(0,0);
            };
            new Harmony("pippi.test.rattle.movie").Patch(AccessTools.Method(typeof(NAudioManager),"PlayOneShot",
                [typeof(string),typeof(Dictionary<string,float>),typeof(float)]),
                prefix:new HarmonyMethod(typeof(ReplayCheck),nameof(NativeDrumSound)));
            loggingDrums=true;
        }
        async Task Pause(double s)=>await tree.ToSignal(tree.CreateTimer(s),SceneTreeTimer.SignalName.Timeout);
        void Yes(string label,bool value)=>Check(label,value?1:0,1);
        int Tier(int a,int b)=>light?a:b;
        async Task Fight(bool tangle,int flags,bool edge=false)
        {
            bool white=(flags&64)!=0, dt=(flags&2)!=0, nc=(flags&4)!=0, fl=(flags&8)!=0;
            string tag=tangle?"tangled":"normal";
            int goal=Tier(4,5)+(white?2:0),opening=Tier(11,13),roll=Tier(4,5),hits=white?4:3,gain=Tier(2,3);
            SetChallenges(run,flags);
            if(!movie && me.MaxHp<300)await CreatureCmd.SetMaxHp(me,300);
            await CreatureCmd.Heal(me,me.MaxHp);
            await RunManager.Instance.EnterRoomDebug(RoomType.Elite,MapPointType.Elite,ModelDb.Encounter<RattleOniFight>().ToMutable(),false);
            await WaitFor(()=>player.PlayerCombatState?.Phase==PlayerTurnPhase.Play,"rattle elite");
            var combat=me.CombatState!;
            var enemy=combat.Enemies.Single();
            var model=enemy.Monster!;
            var node=enemy.GetCreatureNode()!;
            var body=node.Visuals.GetNode<Node2D>("%Visuals");
            var clips=new List<string>();
            int started=0;
            body.ChildEnteredTree+=child=>{
                if(child is not AudioStreamPlayer voice)return;
                RattleRecordedStreams.Add(voice.Stream);
                string key=Path.GetFileNameWithoutExtension(voice.Stream.ResourcePath);
                MarkDrum($"CLIP {key} {body.Get("motion")} {voice.PitchScale:F5} oni {body.Get("age").AsDouble():F3}");
                clips.Add(key);
                Yes("bus "+key,voice.Bus.ToString()=="PippiBeatmapSfx");
                Callable.From(()=>{if(GodotObject.IsInstanceValid(voice)&&voice.Playing)started++;}).CallDeferred();
            };
            Yes("solo elite",model is RattleOni && run.CurrentRoom!.RoomType==RoomType.Elite);
            Yes("native hover rule",enemy.HasPower<AlternatingBeatsPower>());
            Check("HP",enemy.MaxHp,Tier(124,158));
            Check("bestiary",model.GenerateBestiaryMoveList(node.Visuals).Count,3);
            Check("no progress text",body.FindChildren("*","Label",true,false).Count,0);
            Check("hide progress in white FL",body.Get("conceal").AsBool()?1:0,fl&&white?1:0);
            MarkDrum($"BEGIN {tag} light={light} flags={flags}");
            await Pause(movie?1.62:.44);
            void State(int count,int expectSide)
            {
                Check("stud capacity",body.Get("goal").AsInt32(),goal);
                Check("lit studs",goal-body.Get("remaining").AsInt32(),count);
                Check("next bead",body.Get("next_side").AsInt32(),expectSide);
                Check("lock",body.Get("tangled").AsBool()?1:0,count==goal?1:0);
            }
            int[] Intent(string move,params int[] expected)
            {
                Yes("move "+move,model.NextMove.Id==move+"_MOVE");
                var preview=(IReadOnlyList<AbstractIntent>)AccessTools.Method(ModType("Difficulty.PippiTempoCombat"),"Preview")
                    .Invoke(null,[model.NextMove,node])!;
                var totals=preview.OfType<AttackIntent>().Select(x=>x.GetTotalDamage([me],enemy)).ToArray();
                MarkDrum($"INTENT {tag} {move} {string.Join('+',totals)}");
                if(fl)Yes("FL hides attacks",preview.All(x=>x is UnknownIntent));
                else
                {
                    Yes("intent totals "+string.Join("/",expected),totals.SequenceEqual(expected));
                    Check("native intent count",node.IntentContainer.GetChildCount(),expected.Length+(move=="FINISH"?1:0));
                }
                return expected;
            }
            async Task Turn(int[] attacks)
            {
                int turn=player.PlayerCombatState!.TurnNumber,hp=me.CurrentHp,block=me.Block;
                MarkDrum($"TURN {tag} {turn}");
                CombatManager.Instance.SetReadyToEndTurn(player,canBackOut:false);
                await WaitFor(()=>player.PlayerCombatState?.TurnNumber>turn&&player.PlayerCombatState.Phase==PlayerTurnPhase.Play,"rattle next turn");
                await Pause(movie?1.1:.37);
                Check("actual damage after block",hp-me.CurrentHp,Math.Max(0,attacks.Sum()-block));
                MarkDrum($"RESOLVED {tag} {turn} hp={me.CurrentHp}");
            }
            async Task Play<T>(bool repeat=false) where T:CardModel
            {
                var card=player.PlayerCombatState!.Hand.Cards.OfType<T>().FirstOrDefault();
                if(card==null)
                {
                    card=combat.CreateCard<T>(player);
                    await CardPileCmd.AddGeneratedCardToCombat(card,PileType.Hand,player);
                }
                if(repeat)card.BaseReplayCount=1;
                MarkDrum("CARD "+typeof(T).Name);
                var action=new PlayCardAction(card,card.Type==CardType.Attack?enemy:null);
                RunManager.Instance.ActionQueueSynchronizer.RequestEnqueue(action);
                await WaitFor(()=>action.State.ToString() is "Finished" or "Canceled","manual rattle card");
                Yes("played "+typeof(T).Name,action.State.ToString()=="Finished");
                await Pause(movie?.58:.29);
            }
            int[] Extra(int main,bool yes,int plus=0)=>yes?[main,opening+plus]:[main];
            State(0,0);
            int taps=0;
            async Task AddTap()
            {
                if(taps%2==0)await Play<StrikePippi>();
                else await Play<DefendPippi>();
                taps++;
                State(taps,taps%2==1?2:1);
            }
            if(edge)
            {
                var auto=combat.CreateCard<StrikePippi>(player);
                await CardPileCmd.AddGeneratedCardToCombat(auto,PileType.Draw,player);
                await CardCmd.AutoPlay(ctx,auto,enemy);
                State(0,0);
                await PlayerCmd.GainEnergy(6,player);
                await Play<Pippi.PippiCode.Cards.Stream>(true);
                taps=1;State(1,2);
                await Play<StrikePippi>();State(1,2);
                await Play<Composure>();State(1,2);
                await AddTap();
            }
            else { await AddTap();await AddTap(); }
            if(white)await AddTap();
            await Turn(Intent("OPENING",Extra(opening,nc)));
            while(taps<Math.Min(goal-1,white?6:4))
            {
                if(!movie && player.PlayerCombatState!.Energy==0)await PlayerCmd.GainEnergy(1,player);
                await AddTap();
            }
            if(edge&&light)await AddTap();
            await Turn(Intent("ROLL",Extra(roll*hits,dt || (white&&nc))));
            Intent("FINISH",Extra(taps==goal?Tier(6,7):Tier(25,30),white&&dt,gain));
            MarkDrum("BEFORE_LAST "+tag);
            if(movie)await Pause(.74);
            if(tangle)
            {
                while(taps<goal)await AddTap();
                await Pause(movie?1.16:.45);
                Yes("ropes tied",body.Get("knot").AsDouble()>.99);
                if(edge){await PlayerCmd.GainEnergy(1,player);await Play<DefendPippi>();State(goal,goal%2==1?2:1);}
            }
            else
            {
                if(!movie){if(taps%2==0)await Play<DefendPippi>();else await Play<StrikePippi>();State(taps,taps%2==0?1:2);}
                await Pause(movie?.48:.15);
            }
            await Turn(Intent("FINISH",Extra(tangle?Tier(6,7):Tier(25,30),white&&dt,gain)));
            Check("strength gained in either outcome",enemy.GetPowerAmount<StrengthPower>(),gain);
            State(0,0);
            Yes("released ropes",body.Get("knot").AsDouble()<.01);
            Intent("OPENING",Extra(opening+gain,nc,gain));
            Check("roll strikes",clips.Count(k=>k.StartsWith("roll_")),hits);
            Check("opening incl extras",clips.Count(k=>k=="opening"),1+(nc?1:0)+(dt||white&&nc?1:0)+(white&&dt?1:0));
            Check("heavy",clips.Count(k=>k=="thunder"),tangle?0:1);
            Check("muffled",clips.Count(k=>k=="muffle"),tangle?1:0);
            Check("knot",clips.Count(k=>k=="knot"),tangle?1:0);
            Check("valid taps only",clips.Count(k=>k is "red" or "blue"),taps);
            if(edge)
            {
                await Play<DefendPippi>();State(1,1);
                await Turn(Extra(opening+gain,nc,gain));
                Intent("ROLL",Extra((roll+gain)*hits,dt||white&&nc,gain));
            }
            await Pause(movie?.68:.05);
            MarkDrum("FINISH "+tag);
            await CreatureCmd.Damage(ctx,new[]{enemy},enemy.CurrentHp,ValueProp.Unpowered|ValueProp.Unblockable,me,null,null);
            await Pause(1.38);
            Check("one fall",clips.Count(k=>k=="fall"),1);
            Check("voices started",started,clips.Count);
            MarkDrum("END "+tag);
            await Pause(.55);
        }
        switch(suite)
        {
            case "pair":await Fight(false,0);await Fight(true,0);break;
            case "normal":await Fight(false,0);break;
            case "tangled":await Fight(true,0);break;
            case "tempo":await Fight(false,64|2);await Fight(true,64|2);await Fight(true,4,true);break;
            case "mask":await Fight(true,64|4|8);break;
            default:throw new ArgumentException(suite);
        }
        if(!movie)
        {
            RattlePools<Overgrowth>(GameMode.Standard,true,false);
            RattlePools<Underdocks>(GameMode.Dread,true,false);
            RattlePools<Overgrowth>(GameMode.Standard,false,false);
            RattlePools<Underdocks>(GameMode.Standard,true,true);
            Check("no later acts",ModelDb.Act<Hive>().AllEncounters.Concat(ModelDb.Act<Glory>().AllEncounters)
                .OfType<RattleOniFight>().Count(),0);
        }
    }
}
