using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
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
using Rng = MegaCrit.Sts2.Core.Random.Rng;

public static partial class ReplayCheck
{
    private static async Task VerifyEnsemble(NGame game, bool light, string suite)
    {
        var tree = (SceneTree)Engine.GetMainLoop();
        bool movie = !string.IsNullOrWhiteSpace(Engine.GetWriteMoviePath());
        var player = Player.CreateForNewRun<PippiCharacter>(UnlockState.all, 1);
        ActModel first = light ? ModelDb.Act<Overgrowth>() : ModelDb.Act<Underdocks>();
        var run = await game.StartNewSingleplayerRun(player, false,
            [first, ModelDb.Act<Hive>(), ModelDb.Act<Glory>()], [], "SOUNDGARDEN", GameMode.Standard, false, 0, null);
        var ctx = new ThrowingPlayerChoiceContext();
        var me = player.Creature;
        SaveManager.Instance.PrefsSave.FastMode = FastModeType.Normal;
        ModType("Settings.PippiAudioSettings").GetProperty("FastSolo")!.SetValue(null,!movie);
        Engine.TimeScale = movie ? 1 : 2.6;
        if (movie)
        {
            ReportLine($"Movie {Engine.GetWriteMoviePath()} driver={AudioServer.GetDriverName()}");
            if (AudioServer.GetDriverName() != "Dummy") throw new InvalidOperationException("File output only");
            Engine.GetSingleton("FmodServer").Call("mute_all_events");
            if (!loggingDrums)
            {
                // Focus changes can restore the private profile's zero master
                // volume mid-recording. Keep only the file writer audible.
                tree.ProcessFrame += () =>
                {
                    if (AudioServer.GetDriverName() != "Dummy" || string.IsNullOrEmpty(Engine.GetWriteMoviePath())) return;
                    if (AudioServer.IsBusMute(0)) AudioServer.SetBusMute(0,false);
                    if (AudioServer.GetBusVolumeDb(0)!=0) AudioServer.SetBusVolumeDb(0,0);
                };
                new Harmony("pippi.test.ensemble.movie").Patch(AccessTools.Method(typeof(NAudioManager), "PlayOneShot",
                    [typeof(string),typeof(Dictionary<string,float>),typeof(float)]),
                    prefix:new HarmonyMethod(typeof(ReplayCheck),nameof(NativeDrumSound)));
            }
            loggingDrums = true;
        }
        async Task Pause(double seconds) => await tree.ToSignal(tree.CreateTimer(seconds),SceneTreeTimer.SignalName.Timeout);
        int Tier(int a,int b) => light ? a : b;
        void Yes(string label,bool value) => Check(label,value ? 1 : 0,1);
        var seeds = new Dictionary<int,ulong>();
        var seats = ModelDb.Encounter<HitSoundBand>().AllPossibleMonsters.Select(x => x.GetType()).ToArray();
        var frequencies = new int[4];
        for (ulong seed=0; seed<256; seed++)
        {
            var sample = ModelDb.Encounter<HitSoundBand>().ToMutable();
            sample.DebugSetRng(seed);
            sample.GenerateMonstersWithSlots(run);
            var lineup = sample.MonstersWithSlots.Select(x => x.Item1.GetType()).ToArray();
            int omitted = Array.FindIndex(seats,t => !lineup.Contains(t));
            if (!seats.Where((_,i) => i!=omitted).SequenceEqual(lineup)) throw new Exception("Band order");
            frequencies[omitted]++;
            seeds.TryAdd(omitted,seed);
        }
        Yes("four seeded trios "+string.Join("/",frequencies),frequencies.All(i => i>35 && i<95));
        var clips = new List<string>();
        int started=0, mask=0;
        string key="";
        bool White() => (mask & 64)!=0;
        Node2D Body(Creature c) => c.GetCreatureNode()!.Visuals.GetNode<Node2D>("%Visuals");
        async Task<Creature[]> Enter(string label, EncounterModel e, int flags)
        {
            key=label;
            mask=flags;
            clips.Clear();
            started=0;
            SetChallenges(run,flags);
            if (!movie && me.MaxHp<350) await CreatureCmd.SetMaxHp(me,350);
            await CreatureCmd.Heal(me,me.MaxHp);
            await RunManager.Instance.EnterRoomDebug(RoomType.Monster,MapPointType.Monster,e,false);
            await WaitFor(() => player.PlayerCombatState?.Phase==PlayerTurnPhase.Play,"enter "+key);
            if (movie)
            {
                AudioServer.SetBusVolumeDb(0,0);
                AudioServer.SetBusMute(0,false);
            }
            var enemies=me.CombatState!.Enemies.ToArray();
            MarkDrum($"BEGIN {key} light={light} mask={mask}");
            float left=float.MinValue;
            foreach (var c in enemies)
            {
                var body=Body(c);
                string art=body.Get("species").AsString();
                int expected=art switch {
                    "serpent"=>Tier(47,54),"tick"=>Tier(11,13),"stack"=>Tier(67,80),"mouse"=>Tier(22,26),
                    "bird"=>Tier(20,24),"monkey"=>Tier(23,27),"clam"=>Tier(25,29),"clover"=>Tier(68,81),_=>-1 };
                Check(art+" HP",c.MaxHp,expected);
                int moves=art switch { "serpent" or "stack"=>3,"clover"=>4,_=>2 };
                Check(art+" bestiary moves",c.Monster!.GenerateBestiaryMoveList(c.GetCreatureNode()!.Visuals).Count,moves);
                Yes(art+" position "+body.GlobalPosition,body.GlobalPosition.X>left);
                left=body.GlobalPosition.X;
                ReportLine($"NAME {art} {c.Monster!.Title.GetFormattedText()}");
                body.ChildEnteredTree += child =>
                {
                    if (child is not AudioStreamPlayer v) return;
                    var clip=Path.GetFileNameWithoutExtension(v.Stream.ResourcePath);
                    MarkDrum($"CLIP {clip} {body.Get("motion")} {v.PitchScale:F5} {art} {body.Get("age").AsDouble():F3}");
                    clips.Add(clip);
                    if (clip=="shed") Check("detached disk number",body.Get("lost").AsInt32(),
                        c.GetPowerAmount<CircleStackPower>()+1);
                    Yes("bus "+clip,v.Bus.ToString()=="PippiBeatmapSfx");
                    Callable.From(()=>{ if (GodotObject.IsInstanceValid(v) && v.Playing) started++; }).CallDeferred();
                };
            }
            await Pause(movie ? 1.45 : .48);
            return enemies;
        }
        IReadOnlyList<AbstractIntent> Preview(Creature c) => (IReadOnlyList<AbstractIntent>)
            AccessTools.Method(ModType("Difficulty.PippiTempoCombat"),"Preview")
                .Invoke(null,[c.Monster!.NextMove,c.GetCreatureNode()!])!;
        int[] Damage(Creature c) => Preview(c).OfType<AttackIntent>().Select(i => i.GetTotalDamage([me],c)).ToArray();
        async Task Turn(bool last=false)
        {
            int turn=player.PlayerCombatState!.TurnNumber;
            int hp=me.CurrentHp, block=me.Block, total=0;
            bool extra=(mask & 2)!=0 ? (White() ? turn%3!=1 : turn%3==2) :
                (mask & 4)!=0 && (White() ? turn%3!=0 : turn%3==1);
            foreach (var c in me.CombatState!.Enemies.Where(x => x.IsAlive))
            {
                string move=c.Monster!.NextMove.Id;
                bool assist=move is "POLISH_MOVE" or "REVERSE_MOVE" or "RESTACK_MOVE" or "WHISTLE_MOVE" or "OPEN_MOVE" or "WINDUP_MOVE";
                var values=Damage(c);
                MarkDrum($"INTENT {key} {turn} {move} {string.Join('+',values)}");
                if ((mask & 8)!=0) continue;
                Check(move+" attacks",values.Length,assist ? 0 : extra && move!="FINALE_MOVE" ? 2 : 1);
                Check(move+" shown",c.GetCreatureNode()!.IntentContainer.GetChildCount(),Preview(c).Count);
                total+=values.Sum();
            }
            MarkDrum($"TURN {key} {turn}");
            CombatManager.Instance.SetReadyToEndTurn(player,canBackOut:false);
            if (last) await WaitFor(()=>!CombatManager.Instance.IsInProgress,"clover victory");
            else await WaitFor(()=>player.PlayerCombatState?.TurnNumber>turn && player.PlayerCombatState.Phase==PlayerTurnPhase.Play,"next "+key);
            await Pause(last ? 2.2 : movie ? .84 : .36);
            MarkDrum($"RESOLVED {key} {turn} hp={me.CurrentHp}");
            if ((mask & 8)==0) Check("damage agrees with displayed attacks",hp-me.CurrentHp,Math.Max(0,total-block));
            Yes("alive",me.IsAlive);
        }
        async Task Hit(Creature c, int amount, ValueProp p)
        {
            await CreatureCmd.Damage(ctx,new[]{c},amount,p,me,null,null);
        }
        async Task Kill(Creature c)
        {
            MarkDrum("FINISH "+Body(c).Get("species"));
            await Hit(c,c.CurrentHp,ValueProp.Unpowered|ValueProp.Unblockable);
            await Pause(1.12);
        }
        async Task End(params Creature[] survivors)
        {
            foreach (var c in survivors) if (c.IsAlive) await Kill(c);
            await Pause(.52);
            Check("all voices started",started,clips.Count);
            MarkDrum("END "+key);
            await Pause(.5);
        }
        async Task Play<T>(Creature target) where T: CardModel
        {
            MarkDrum("CARD "+typeof(T).Name);
            await PlayTestCard(player,me.CombatState!.CreateCard(ModelDb.Card<T>(),player),target);
            await Pause(movie ? .84 : .4);
        }
        async Task Solo(int flags)
        {
            var s=(await Enter("solo",ModelDb.Encounter<ReturnSerpentWeak>().ToMutable(),flags))[0];
            if (movie) await Play<StrikePippi>(s);
            await Turn();
            await Turn();
            Check("reverse strength",s.GetPowerAmount<StrengthPower>(),Tier(1,2));
            Check("reverse block",s.Block,Tier(6,8));
            await Turn();
            Check("bite contacts",clips.Count(x=>x is "bite" or "snap"),White()?3:2);
            await End(s);
        }
        async Task Nest(int flags)
        {
            var es=await Enter("nest",ModelDb.Encounter<SliderNest>().ToMutable(),flags);
            var (l,s,r)=(es[0],es[1],es[2]);
            Yes("staggered opener",l.Monster!.NextMove.Id=="POLISH_MOVE" && r.Monster!.NextMove.Id=="BOUNCE_MOVE");
            Check("first polish already forecast",Damage(s)[0],Tier(6,7)+(White()?2:1));
            await Turn();
            await Turn();
            Check("both supports and reverse",s.GetPowerAmount<StrengthPower>(),Tier(1,2)+(White()?4:2));
            if (movie && me.CurrentHp<Damage(s).Sum()+7)
                await CreatureCmd.GainBlock(me,15,ValueProp.Move,null,fast:true);
            await Turn();
            await Kill(s);
            await Turn();
            Check("surviving louse polishes itself",r.GetPowerAmount<StrengthPower>(),White()?2:1);
            await End(l,r);
        }
        async Task Stack(int flags)
        {
            var bug=(await Enter("stack",ModelDb.Encounter<StackedBugFight>().ToMutable(),flags))[0];
            int layers=White()?6:4;
            void Count(int value)
            {
                Check("layers",bug.GetPowerAmount<CircleStackPower>(),value);
                Check("visible layers",Body(bug).Get("count").AsInt32(),value);
                if (value>0 && bug.Monster!.NextMove.Id=="JUMP_MOVE")
                    Check("live hit count",bug.Monster.NextMove.Intents.OfType<MultiAttackIntent>().Single().Repeats,value);
            }
            Count(layers);
            if ((mask & 1)!=0)
            {
                int hp=bug.CurrentHp;
                await Hit(bug,1,ValueProp.Move);
                Check("HD stopped HP loss",bug.CurrentHp,hp);
                Count(--layers);
                await CreatureCmd.GainBlock(bug,8,ValueProp.Move,null,fast:true);
                await Hit(bug,2,ValueProp.Move);
                Check("block absorbed",bug.Block,6);
                Count(--layers);
                await Hit(bug,1,ValueProp.Unpowered);
                Count(layers);
            }
            else
            {
                await Play<StrikePippi>(bug);
                Count(--layers);
            }
            await Turn();
            Count(0);
            Check("jump sounds",clips.Count(x=>x=="jump"),layers);
            await Turn();
            await Turn();
            Count(White()?6:4);
            await Play<Pippi.PippiCode.Cards.Stream>(bug);
            // Unupgraded Stream hits three times in Light and five otherwise.
            Count(Math.Max(1,(White()?6:4)-Tier(3,5)));
            await Turn();
            Count(0);
            await End(bug);
        }
        async Task Clover(int flags, bool kill=false)
        {
            var c=(await Enter(light ? "flower" : "clover",ModelDb.Encounter<SpringCloverFight>().ToMutable(),flags))[0];
            var room=(CombatRoom)run.CurrentRoom!;
            Check("four leaves",Body(c).Get("count").AsInt32(),4);
            await Turn();
            Check("one leaf per main",Body(c).Get("count").AsInt32(),3);
            await Turn();
            Check("pair costs one leaf",Body(c).Get("count").AsInt32(),2);
            int final=White()?Tier(16,20):Tier(26,32);
            Yes("windup only buffs",c.Monster!.NextMove.Id=="WINDUP_MOVE" &&
                c.Monster.NextMove.Intents.Single() is BuffIntent);
            Check("no advance damage label",Body(c).FindChildren("*","Label",true,false).Count,0);
            await Turn();
            Check("last leaf",Body(c).Get("count").AsInt32(),1);
            if ((flags&8)==0)
            {
                Yes("native finale attack turn",c.Monster.NextMove.Id=="FINALE_MOVE");
                Check("finale only",Damage(c).Single(),final*(White()?2:1));
            }
            if (kill)
            {
                await End(c);
                Check("no postmortem finale",clips.Count(x=>x=="finale"),0);
                return;
            }
            await Turn(true);
            Check("four leaf cues",clips.Count(x=>x=="leaf"),4);
            Check("wither once",clips.Count(x=>x=="wither"),1);
            Yes("survival gives normal rewards",room.Encounter.ShouldGiveRewards && room.GoldProportion==1f && !CombatManager.Instance.IsInProgress);
            await End();
        }
        async Task Band(int missing, int flags)
        {
            var e=ModelDb.Encounter<HitSoundBand>().ToMutable();
            e.DebugSetRng(seeds[missing]);
            var es=await Enter("band"+missing,e,flags);
            Yes("seeded trio",es.Select(c=>c.Monster!.GetType()).SequenceEqual(seats.Where((_,i)=>i!=missing)));
            var mouse=es.FirstOrDefault(c=>c.Monster is BeatMouse);
            var bird=es.FirstOrDefault(c=>c.Monster is WhistleBird);
            var monkey=es.FirstOrDefault(c=>c.Monster is ClapMonkey);
            var clam=es.FirstOrDefault(c=>c.Monster is CymbalClam);
            if (mouse!=null && missing==2) await Play<StrikePippi>(es[^1]);
            await Turn();
            foreach (var c in es)
            {
                int guard=c==clam?Tier(5,6):0;
                if (mouse!=null && c!=mouse && (White() || c==es[missing==2?2:1])) guard+=Tier(4,5);
                Check("ally guard "+c.Monster!.Id, c.Block,guard);
                Check("team buff",c.GetPowerAmount<StrengthPower>(),bird==null?0:White()?2:1);
            }
            if (clam!=null) Check("clam Vigor",clam.GetPowerAmount<VigorPower>(),White()?2:0);
            await Turn();
            if (monkey!=null)
            {
                Check("double contacts",clips.Count(x=>x is "overhead" or "down" or "encore"),White()?3:2);
                CheckMonkey(monkey);
            }
            if (bird!=null) Yes("second peck scheduled",bird.Monster!.NextMove.Id=="PECK_MOVE");
            if (!movie && missing==3)
            {
                await Kill(monkey!);
                await Turn();
                Yes("two pecks then whistle",bird!.Monster!.NextMove.Id=="WHISTLE_MOVE");
                await Kill(bird);
                await Turn();
                await Turn();
                Check("lone mouse guards self",mouse!.Block,Tier(4,5));
            }
            await End(es);
        }
        async Task RemoveSupport()
        {
            var es=await Enter("remove-louse",ModelDb.Encounter<SliderNest>().ToMutable(),64|4);
            Check("two planned snake strikes",Damage(es[1]).Sum(),2*(Tier(6,7)+2));
            await Kill(es[0]);
            Check("polish removed from both strikes",Damage(es[1]).Sum(),2*Tier(6,7));
            await Turn();
            await End(es);
            var e=ModelDb.Encounter<HitSoundBand>().ToMutable();
            e.DebugSetRng(seeds[0]);
            es=await Enter("remove-bird",e,64|4);
            await Kill(es[0]);
            Check("whistle removed from both claps",Damage(es[1]).Sum(),2*Tier(5,6));
            await Turn();
            await End(es);
        }
        switch (suite)
        {
            case "pools":
                CheckEnsemblePools<Overgrowth>(GameMode.Standard,true,false);
                CheckEnsemblePools<Underdocks>(GameMode.Dread,true,false);
                CheckEnsemblePools<Overgrowth>(GameMode.Standard,false,false);
                CheckEnsemblePools<Underdocks>(GameMode.Standard,true,true);
                Check("absent from act two",ModelDb.Act<Hive>().AllEncounters.OfType<PippiFirstActEncounter>().Count(),0);
                Check("absent from act three",ModelDb.Act<Glory>().AllEncounters.OfType<PippiFirstActEncounter>().Count(),0);
                await RemoveSupport();
                break;
            case "sliders": await Solo(0); await Nest(64); break;
            case "nest": await Nest(64); break;
            case "band0": await Band(0,64); break;
            case "band1": await Band(1,64); break;
            case "band2": await Band(2,0); break;
            case "band3": await Band(3,0); break;
            case "stack": await Stack(64); break;
            case "spring": await Clover(64); break;
            case "spring-base": await Clover(0); break;
            case "spring-dt": await Clover(64|2); break;
            case "band-a": await Band(3,0); await Band(2,0); break;
            case "band-b": await Band(1,64); await Band(0,64); break;
            case "tempo": await Solo(64|2); await Nest(64|4); await Stack(64|2|1); break;
            case "band-speed": await Band(3,64|4); await Band(0,64|4); await Band(2,0); break;
            case "endings": await Clover(64|4); await Clover(2); await Clover(64|8,true); break;
            case "base": await Solo(0); await Nest(0); await Stack(0); await Band(1,0); break;
            default: throw new ArgumentException(suite);
        }
    }

    private static void CheckEnsemblePools<T>(GameMode mode,bool pippi,bool custom) where T:ActModel
    {
        var types=new HashSet<Type>();
        int bad=0;
        for(int seed=0;seed<24;seed++)
        {
            var act=ModelDb.Act<T>().ToMutable();
            var p=pippi?Player.CreateForNewRun<PippiCharacter>(UnlockState.all,1):
                Player.CreateForNewRun<Ironclad>(UnlockState.all,1);
            var run=RunState.CreateForNewRun([p],[act,ModelDb.Act<Hive>().ToMutable(),ModelDb.Act<Glory>().ToMutable()],
                [],mode,custom,0,"ENSEMBLE"+seed);
            act.GenerateRooms(run);
            var rooms=act.GetRoomsDebug().normalEncounters;
            var reload=ActModel.FromSave(act.ToSave()).GetRoomsDebug().normalEncounters;
            if (!rooms.Select(x=>x.Id).SequenceEqual(reload.Select(x=>x.Id))) bad++;
            foreach(var (e,i) in rooms.Select((e,i)=>(e,i)))
            {
                if (e is not PippiFirstActEncounter) continue;
                types.Add(e.GetType());
                if ((i<3)!=e.IsWeak) bad++;
            }
        }
        string label=$"{typeof(T).Name} {mode} Pippi={pippi} custom={custom}";
        Check(label+" placement and save errors",bad,0);
        Check(label+" distinct encounters",types.Count,pippi&&!custom?8:0);
    }

    private static void CheckMonkey(Creature monkey)
    {
        var m=monkey.Monster!.MoveStateMachine!;
        var saved=m.StateLog.ToArray();
        var rng=new Rng(923,"clap-sequence");
        var choose=m.States["AFTER_DOUBLE"];
        try
        {
            m.StateLog.Clear();
            m.StateLog.Add(m.States["CLAP_MOVE"]);
            m.StateLog.Add(m.States["DOUBLE_MOVE"]);
            int repeat=Enumerable.Range(0,512).Count(_=>choose.GetNextState(monkey,rng)=="DOUBLE_MOVE");
            Check($"even branch ({repeat}/512)",repeat is >200 and <312 ? 1:0,1);
            m.StateLog.Add(m.States["DOUBLE_MOVE"]);
            Check("no third double",Enumerable.Range(0,64).Count(_=>choose.GetNextState(monkey,rng)=="DOUBLE_MOVE"),0);
        }
        finally { m.StateLog.Clear(); m.StateLog.AddRange(saved); }
    }
}
