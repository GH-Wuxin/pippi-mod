using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Combat.History.Entries;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Map;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Acts;
using MegaCrit.Sts2.Core.Models.Cards;
using MegaCrit.Sts2.Core.Models.Characters;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Nodes.Audio;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Saves;
using MegaCrit.Sts2.Core.Settings;
using MegaCrit.Sts2.Core.Unlocks;
using MegaCrit.Sts2.Core.ValueProps;
using Pippi.PippiCode.Cards;
using Pippi.PippiCode.Monsters;
using PippiCharacter=Pippi.PippiCode.Character.Pippi;

public static partial class ReplayCheck
{
    private static async Task VerifyHive(NGame game,bool light,string suite)
    {
        var tree=(SceneTree)Engine.GetMainLoop();
        var manager=RunManager.Instance;
        bool movie=!string.IsNullOrWhiteSpace(Engine.GetWriteMoviePath());
        var flags=suite.Split('-').ToHashSet();
        bool white=flags.Contains("white"),dt=flags.Contains("dt"),nc=flags.Contains("nc"),hr=flags.Contains("hr"),fl=flags.Contains("mask");
        int asc=flags.Contains("asc")?9:0;
        int Tier(int a,int b)=>light?a:b;
        int Hp(int a,int b)=>(int)Math.Round(Tier(a,b)*(asc>0?1.08m:1m))*(hr?5:1);
        void Yes(string s,bool ok)=>Check(s,ok?1:0,1);
        var player=Player.CreateForNewRun<PippiCharacter>(UnlockState.all,1);
        var run=await game.StartNewSingleplayerRun(player,false,
            [ModelDb.Act<Overgrowth>(),ModelDb.Act<Hive>(),ModelDb.Act<Glory>()],[],"FRUITCATCHER",hr?GameMode.Dread:GameMode.Standard,false,asc,null);
        SaveManager.Instance.PrefsSave.FastMode=FastModeType.Normal;
        ModType("Settings.PippiAudioSettings").GetProperty("FastSolo")!.SetValue(null,!movie);
        await manager.EnterAct(1,false);
        Check("Hive index",run.CurrentActIndex,1);
        SetChallenges(run,(white?64:0)|(dt?2:0)|(nc?4:0)|(fl?8:0),hr);
        Yes("HR active exactly when requested",(bool)AccessTools.Method(ModType("Difficulty.HardRockLobby"),"Active").Invoke(null,[run])! == hr);
        var me=player.Creature;
        var ctx=new ThrowingPlayerChoiceContext();
        Engine.TimeScale=movie?1:2.6;
        async Task Pause(double s)=>await tree.ToSignal(tree.CreateTimer(s),SceneTreeTimer.SignalName.Timeout);
        if(movie)
        {
            if(AudioServer.GetDriverName()!="Dummy")throw new Exception("Only record to file");
            // Dummy writes only the movie. The separate FMOD output stays muted.
            SaveManager.Instance.PrefsSave.MuteInBackground=false;
            tree.Root.GuiDisableInput=true;
            Engine.GetSingleton("FmodServer").Call("mute_all_events");
            var drawn=Engine.GetFramesDrawn();
            tree.ProcessFrame+=()=>{
                if(AudioServer.GetDriverName()!="Dummy"||string.IsNullOrEmpty(Engine.GetWriteMoviePath()))return;
                // A minimized window may stop presenting while MovieWriter keeps
                // sampling. Draw the viewport offscreen in that case.
                var now=Engine.GetFramesDrawn();
                if(now==drawn || !DisplayServer.WindowCanDraw())RenderingServer.ForceDraw(false,1.0/60);
                drawn=now;
                if(AudioServer.IsBusMute(0))AudioServer.SetBusMute(0,false);
                if(AudioServer.GetBusVolumeDb(0)!=0)AudioServer.SetBusVolumeDb(0,0);
            };
            new Harmony("pippi.test.hive.movie").Patch(AccessTools.Method(typeof(NAudioManager),"PlayOneShot",
                [typeof(string),typeof(Dictionary<string,float>),typeof(float)]),
                prefix:new HarmonyMethod(typeof(ReplayCheck),nameof(NativeDrumSound)));
            loggingDrums=true;
        }
        int clips=0;
        tree.NodeAdded+=child=>{
            if(child is not AudioStreamPlayer v || v.Stream==null)return;
            var path=v.Stream.ResourcePath;
            if(!path.Contains("/monsters/act2/")&&!path.Contains("/monsters/drum_beasts/"))return;
            MarkDrum($"CLIP {Path.GetFileNameWithoutExtension(path)} {path.Split('/')[^2]} {v.PitchScale:F5} {v.VolumeDb:F2}");
            clips++;
            Yes("sound bus",v.Bus.ToString()=="PippiBeatmapSfx");
        };
        var seeds=new Dictionary<Type,ulong>();
        var draws=new Dictionary<Type,int>();
        for(ulong i=0;i<192;i++)
        {
            var enc=ModelDb.Encounter<BigDrumDuo>().ToMutable();enc.DebugSetRng(i);enc.GenerateMonstersWithSlots(run);
            var type=enc.MonstersWithSlots[1].Item1.GetType();
            seeds.TryAdd(type,i);draws[type]=draws.GetValueOrDefault(type)+1;
        }
        Yes("three partners "+string.Join(",",draws.Values),draws.Count==3&&draws.Values.All(i=>i>36&&i<94));
        if(flags.Contains("pools"))HivePools();
        await CreatureCmd.SetMaxHp(me,hr?1800:movie?240:600);
        Node2D Body(Creature c)=>c.GetCreatureNode()!.Visuals.GetNode<Node2D>("%Visuals");
        IReadOnlyList<AbstractIntent> Preview(Creature c)=>(IReadOnlyList<AbstractIntent>)AccessTools.Method(ModType("Difficulty.PippiTempoCombat"),"Preview")
            .Invoke(null,[c.Monster!.NextMove,c.GetCreatureNode()!])!;
        int[] Hits(Creature c)=>Preview(c).OfType<AttackIntent>().Select(i=>i.Repeats).ToArray();
        Creature[] Live()=>me.CombatState!.Enemies.Where(c=>c.IsAlive).ToArray();
        string key="";
        async Task<Creature[]> Enter(string id)
        {
            key=id;
            await CreatureCmd.Heal(me,me.MaxHp);
            EncounterModel encounter=id switch {
                "pair"=>ModelDb.Encounter<FruitPair>(),"pack" or "left"=>ModelDb.Encounter<FruitPack>(),
                "banana"=>ModelDb.Encounter<BananaRain>(),"red" or "blue" or "grub" or "break"=>ModelDb.Encounter<BigDrumDuo>(),
                "keys" or "xsolo"=>ModelDb.Encounter<KeyPair>(),_=>ModelDb.Encounter<GraveyardPair>()};
            encounter=encounter.ToMutable();
            if(encounter is BigDrumDuo)encounter.DebugSetRng(seeds[id switch{"red"=>typeof(RedDrumBeast),"blue" or "break"=>typeof(BlueDrumBeast),_=>typeof(RollGrub)}]);
            if(encounter is FruitPack)
            {
                ulong i=0;
                while(true){
                    var e=ModelDb.Encounter<FruitPack>().ToMutable();e.DebugSetRng(i);e.GenerateMonstersWithSlots(run);
                    var cherry=e.MonstersWithSlots[1].Item1;
                    if(AccessTools.Property(cherry.GetType(),"Link").GetValue(cherry)==e.MonstersWithSlots[id=="left"?0:2].Item1)break;
                    i++;
                }
                encounter.DebugSetRng(i);
            }
            MarkDrum("ENTER "+id);
            await manager.EnterRoomDebug(RoomType.Monster,MapPointType.Monster,encounter,false);
            await WaitFor(()=>player.PlayerCombatState?.Phase==PlayerTurnPhase.Play,"enter "+id);
            var es=Live();
            float x=float.MinValue;
            foreach(var c in es)
            {
                int hp=c.Monster switch{
                    DashCherry=>Hp(43,69),RollingOrange=>Hp(33,52),BananaBunch=>Hp(44,72),
                    FestivalDrum=>Hp(89,149),RedDrumBeast=>Hp(43,68),BlueDrumBeast=>Hp(39,63),RollGrub=>Hp(62,103),
                    ZKey=>Hp(71,122),XKey=>Hp(62,106),OldMapGhost=>Hp(57,98),_=>-1};
                Check(c.Monster!.Title.GetFormattedText()+" hp",c.MaxHp,hp);
                var v=Body(c);
                Yes("left to right "+v.GlobalPosition,v.GlobalPosition.X>x);x=v.GlobalPosition.X;
                Yes("moves",c.Monster.GenerateBestiaryMoveList(c.GetCreatureNode()!.Visuals).Count>=2);
                foreach(var p in c.Powers.Where(p=>p is HiveRulePower))
                    ReportLine("TIP "+string.Join(" ",p.HoverTips));
            }
            await Pause(movie?1.60:.36);
            MarkDrum("BEGIN "+id);
            await Pause(movie?1.04:.18);
            return es;
        }
        async Task Turn(string expected="")
        {
            var es=Live();
            int round=me.CombatState!.RoundNumber,hp=me.CurrentHp,block=me.Block,total=0;
            var history=CombatManager.Instance.History;
            int first=history.Entries.Count();
            var predicted=new Dictionary<Creature,int>();
            int dominion=me.GetPower<InsatiableDominionPower>()?.DisplayAmount??0;
            var names=string.Join(" ",es.Select(c=>c.Monster!.NextMove.Id.Replace("_MOVE","")));
            if(expected!="")Yes("order "+names,names==expected);
            foreach(var c in es)
            {
                var preview=Preview(c);
                var actual=c.GetCreatureNode()!.IntentContainer.GetChildren().OfType<NIntent>()
                    .Select(n=>(AbstractIntent)AccessTools.Field(typeof(NIntent),"_intent").GetValue(n)!).ToArray();
                Yes("visible intent types",actual.Select(i=>i.GetType()).SequenceEqual(preview.Select(i=>i.GetType())));
                if(fl){Yes("masked",preview.All(i=>i is UnknownIntent));continue;}
                var attacks=actual.OfType<AttackIntent>().ToArray();
                int[] values=attacks.Select(i=>i.GetTotalDamage([me],c)).ToArray();
                bool extra=nc?(white?round%3!=0:round%3==1):dt&&(white?round%3!=1:round%3==2);
                bool assist=c.Monster!.NextMove.Id is "CLIMB_MOVE" or "RIPEN_MOVE" or "LIFT_MOVE" or "GATHER_MOVE" or "BRACE_MOVE" or "RELEASE_MOVE" or "FADE_MOVE" or "RETURN_MOVE";
                Check("attack count "+c.Monster.NextMove.Id,values.Length,assist?0:extra&&c.Monster is not BlueDrumBeast?2:1);
                if(c.Monster is BlueDrumBeast&&!assist)Check("bonus brace",actual.OfType<DefendIntent>().Count(),extra?1:0);
                MarkDrum($"INTENT {key} {round} {c.Monster.NextMove.Id} totals={string.Join('+',values)} hits={string.Join('+',Hits(c))}");
                // The test deliberately gives the first ghost one HP and the
                // player Thorns. Its advertised tempo follow-up dies with it.
                bool interrupted=key=="thorns"&&round==1&&c==es[0];
                predicted[c]=interrupted?values[0]:values.Sum();
                total+=predicted[c];
            }
            MarkDrum("TURN "+key+" "+round);
            CombatManager.Instance.SetReadyToEndTurn(player,canBackOut:false);
            await WaitFor(()=>player.PlayerCombatState?.TurnNumber>round&&player.PlayerCombatState.Phase==PlayerTurnPhase.Play,"next "+key+" "+round);
            await Pause(movie?1.55:.48);
            MarkDrum($"RESOLVED {key} {round} hp={me.CurrentHp}");
            if(!fl)
            {
                // Dread can also deal damage at player turn end, independently
                // of the monster intents. Verify every attacker before summing.
                var incoming=history.Entries.Skip(first).OfType<DamageReceivedEntry>().Where(e=>e.Receiver==me).ToList();
                foreach(var (attacker,amount) in predicted)
                    Check("attack vs intent "+attacker.Monster!.Id.Entry,incoming.Where(e=>e.Dealer==attacker).Sum(e=>e.Result.TotalDamage),amount);
                Check("separate dominion damage",incoming.Where(e=>e.Dealer==null).Sum(e=>e.Result.TotalDamage),dominion);
                Check("net hp after attacks and dominion",hp-me.CurrentHp,Math.Max(0,total+dominion-block));
            }
            Yes("player survived",me.IsAlive);
        }
        async Task Lethal(Creature c,int hp=1)
        {
            if(c.Block>0)await CreatureCmd.LoseBlock(ctx,c,c.Block,me);
            await CreatureCmd.SetCurrentHp(c,hp);
        }
        async Task Play<T>(Creature? c=null) where T:CardModel
        {
            var card=player.PlayerCombatState!.Hand.Cards.OfType<T>().FirstOrDefault();
            if(card==null)
            {
                card=me.CombatState!.CreateCard<T>(player);
                await CardPileCmd.AddGeneratedCardToCombat(card,PileType.Hand,player);
            }
            if(!card.CanPlay())await PlayerCmd.GainEnergy(5,player);
            await Pause(movie?.46:.13);
            MarkDrum("CARD "+key+" "+typeof(T).Name);
            var action=new PlayCardAction(card,c);
            manager.ActionQueueSynchronizer.RequestEnqueue(action);
            await WaitFor(()=>action.State.ToString() is "Finished" or "Canceled","card "+typeof(T).Name);
            Yes("played "+typeof(T).Name,action.State.ToString()=="Finished");
            await Pause(movie?1.27:.68);
        }
        async Task Kill(Creature c){await Lethal(c);await Play<StrikePippi>(c);}
        async Task Clear()
        {
            var live=Live();
            if(live.Length>0)
            {
                foreach(var c in live)await Lethal(c);
                if(live.Length==1)await Play<StrikePippi>(live[0]);else await Play<RepeatSlider>();
            }
            await WaitFor(()=>!CombatManager.Instance.IsInProgress,"clear "+key);
            await Pause(movie?1.25:.68);
            MarkDrum("END "+key);
            await Pause(.38);
        }

        foreach(string id in suite.Split('-'))
        {
            if(id is not ("pair" or "pack" or "left" or "banana" or "red" or "blue" or "grub" or "break" or "keys" or "xsolo" or "ghost" or "right" or "sweep" or "effect" or "thorns"))continue;
            var e=await Enter(id);
            switch(id)
            {
                case "pair":
                    await Turn("RUN ROLL");
                    if(!fl)Check("linked hits",Hits(e[0])[0],white?3:2);
                    await Turn("DIVE DROP");await Turn("RUN CLIMB");
                    Check("saved vigor",e[1].GetPowerAmount<VigorPower>(),white?Tier(3,4):0);
                    if(!movie)await Turn("DIVE ROLL");
                    break;
                case "pack":case "left":
                    await Turn("ROLL RUN CLIMB");
                    await Kill(e[id=="left"?0:2]);
                    Yes("link removed",!e[1].HasPower<DashLinkPower>()&&!Body(e[1]).Get("paired").AsBool());
                    if(!fl)Check("one dive after sever",Hits(e[1])[0],1);
                    await Turn(id=="left"?"DIVE ROLL":"DROP DIVE");
                    break;
                case "banana":
                    await Turn("RIPEN ROLL RAIN");
                    int block=me.Block;await Kill(e[0]);Check("catch",me.Block-block,Tier(13,17));
                    await Turn("DROP RIPEN");await Turn("CLIMB RAIN");
                    if(!movie){block=me.Block;await Kill(e[2]);Check("other catch",me.Block-block,Tier(13,17));}
                    break;
                case "red":
                    await Turn("LIFT DON");await Turn("ACCENT GATHER");await Turn("BOOM BIG_DON");
                    if(!hr)Check("red strength",e[1].GetPowerAmount<StrengthPower>(),Tier(3,4)*(white?2:1));
                    break;
                case "blue":
                    await Turn("LIFT RIM");await Turn("ACCENT BRACE");
                    Check("guard both",e[0].Block,Tier(7,9));
                    await Turn("BOOM KATS");break;
                case "break":
                    await Turn("LIFT RIM");await Kill(e[1]);
                    Yes("mallet dropped",!e[0].HasPower<DrumPartnerPower>()&&!Body(e[0]).Get("paired").AsBool());
                    if(!fl)Check("single accent",Hits(e[0])[0],1);
                    await Turn("ACCENT");break;
                case "grub":
                    await Turn("LIFT DRUMROLL");await Turn("ACCENT GROW");
                    Check("length after first growth",Body(e[1]).Get("count").AsInt32(),white?5:4);
                    if(movie)await Kill(e[0]);
                    await Turn();
                    if(movie&&flags.Contains("seven"))
                    {
                        for(int n=0;n<8&&Body(e[1]).Get("count").AsInt32()<7;n++)await Turn();
                        Check("full length",Body(e[1]).Get("count").AsInt32(),7);
                        await Turn("DRUMROLL");
                    }
                    if(!movie&&!hr)
                    {
                        await Kill(e[0]);
                        for(int n=0;n<15&&Body(e[1]).Get("count").AsInt32()<7;n++)
                        {
                            await CreatureCmd.Heal(me,me.MaxHp);
                            await Turn();
                        }
                        Check("seven reached",Body(e[1]).Get("count").AsInt32(),7);
                        await Turn("DRUMROLL");await Turn("DRUMROLL");
                    }
                    break;
                case "keys":
                    await Turn("PRESS RELEASE");await Turn("RELEASE PRESS");
                    await Kill(e[1]);await Turn("PRESS");await Turn("SOLO");break;
                case "xsolo":
                    await Kill(e[0]);await Turn("RELEASE");Check("lone guard",e[1].Block,Tier(9,13));
                    await Turn("SOLO");Yes("solo gain",!white||e[1].GetPowerAmount<StrengthPower>()>=1);break;
                case "ghost":case "right":case "effect":
                    await Turn("RISE FADE");
                    int ix=id=="ghost"?0:1;
                    var position=e[ix].GetCreatureNode()!.Position;
                    int max=e[ix].MaxHp;
                    if(id=="effect")
                        await CreatureCmd.Damage(ctx,e[ix],e[ix].CurrentHp,ValueProp.Unpowered|ValueProp.Unblockable,me,null,null);
                    else await Kill(e[ix]);
                    await Pause(.5);
                    Check("ghost count",Live().Length,2);
                    var fresh=Live()[ix];
                    Yes("new ghost at original seat",fresh!=e[ix]&&fresh.GetCreatureNode()!.Position.DistanceTo(position)<1f);
                    Check("same max",fresh.MaxHp,max);
                    Check("pending hp",fresh.CurrentHp,(int)Math.Ceiling(max*(white?.55m:.35m)));
                    Check("fresh strength",fresh.GetPowerAmount<StrengthPower>(),white?Tier(3,4):0);
                    Yes("update spent",fresh.HasPower<PendingMapPower>()&&Live().All(c=>!c.HasPower<GraveUpdatePower>()));
                    await Turn(ix==0?"RETURN DIG":"FADE RETURN");
                    await Turn(ix==0?"RISE RISE":"DIG RISE");
                    int Dazes()=>new[]{PileType.Hand,PileType.Draw,PileType.Discard,PileType.Exhaust}.Sum(p=>p.GetPile(player).Cards.OfType<Dazed>().Count());
                    int before=Dazes();
                    await Turn(ix==0?"FADE FADE":"RISE FADE");
                    Check("one dazed",Dazes()-before,1);
                    await Kill(fresh);
                    Check("no second update",Live().Length,1);break;
                case "thorns":
                    var seat=e[0].GetCreatureNode()!.Position;
                    await Lethal(e[0]);
                    await PowerCmd.Apply<ThornsPower>(ctx,me,1,me,null);
                    await Turn("RISE FADE");
                    Check("one update from thorns",Live().Length,2);
                    var returned=Live()[0];
                    Yes("returns to original seat",returned!=e[0]&&returned.HasPower<PendingMapPower>()&&returned.GetCreatureNode()!.Position.DistanceTo(seat)<1);
                    Check("no extra return attack",returned.CurrentHp,(int)Math.Ceiling(e[0].MaxHp*(white?.55m:.35m)));
                    await Turn("RISE DIG");
                    break;
                case "sweep":
                    await Lethal(e[0],1);await Lethal(e[1],3);
                    await Play<RepeatSlider>();
                    Yes("staggered lethal hits in one card suppress update",e.All(c=>c.IsDead)&&!CombatManager.Instance.IsInProgress);
                    break;
            }
            MarkDrum("FINISH "+key);
            await Clear();
        }
        Yes("heard monster cues",clips>0);
        ReportLine("CUES "+clips);
    }

    private static void HivePools()
    {
        foreach(var (mode,pippi,custom) in new[]{(GameMode.Standard,true,false),(GameMode.Dread,true,false),
            (GameMode.Standard,false,false),(GameMode.Standard,true,true)})
        {
            var types=new HashSet<Type>();
            int bad=0;
            for(int seed=0;seed<32;seed++)
            {
                var player=pippi?Player.CreateForNewRun<PippiCharacter>(UnlockState.all,1):Player.CreateForNewRun<Ironclad>(UnlockState.all,1);
                var act=ModelDb.Act<Hive>().ToMutable();
                var run=RunState.CreateForNewRun([player],[ModelDb.Act<Overgrowth>().ToMutable(),act,ModelDb.Act<Glory>().ToMutable()],[],mode,custom,0,"HIVEPOOL"+seed);
                act.GenerateRooms(run);
                var rooms=act.GetRoomsDebug().normalEncounters;
                var restored=ActModel.FromSave(act.ToSave()).GetRoomsDebug().normalEncounters;
                if(!rooms.Select(e=>e.Id).SequenceEqual(restored.Select(e=>e.Id)))bad++;
                foreach(var (e,i) in rooms.Select((e,i)=>(e,i)))
                {
                    if(e is not PippiHiveEncounter)continue;
                    types.Add(e.GetType());
                    if(e.IsWeak!=(i<2))bad++;
                }
                if(run.Acts.Where(a=>a!=act).SelectMany(a=>a.AllRegularEncounters.Concat(a.AllWeakEncounters)).OfType<PippiHiveEncounter>().Any())bad++;
            }
            Check($"Hive placement and restore {mode} pippi={pippi} custom={custom}",bad,0);
            Check("distinct Hive encounters",types.Count,pippi&&!custom?6:0);
        }
    }
}
