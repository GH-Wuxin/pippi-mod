using Godot;
using MegaCrit.Sts2.Core.Nodes.Screens.Map;
using MegaCrit.Sts2.Core.Nodes.Screens;
using MegaCrit.Sts2.Core.Nodes.Screens.Overlays;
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
using MegaCrit.Sts2.Core.Nodes.Cards.Holders;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Saves;
using MegaCrit.Sts2.Core.Settings;
using MegaCrit.Sts2.Core.Unlocks;
using MegaCrit.Sts2.Core.ValueProps;
using Pippi.PippiCode.Cards;
using Pippi.PippiCode.Act4;
using Pippi.PippiCode.Monsters;
using PippiCharacter=Pippi.PippiCode.Character.Pippi;

public static partial class ReplayCheck
{
    private static void PinFestivalBosses()
    {
        var acts=RunManager.Instance.DebugOnlyGetState()!.Acts;
        acts[1].SetBossEncounter(ModelDb.Encounter<ChirouFight>());
        acts[2].SetBossEncounter(ModelDb.Encounter<TaikoFinalFight>());
    }
    private static async Task VerifyFinale(NGame game,bool light,string suite)
    {
        var flags=suite.Split('-').ToHashSet();
        bool movie=!string.IsNullOrWhiteSpace(Engine.GetWriteMoviePath());
        bool white=flags.Contains("white"),dt=flags.Contains("dt"),dread=flags.Contains("dread");
        int act=flags.Contains("two")?1:2;
        var tree=(SceneTree)Engine.GetMainLoop();
        var manager=RunManager.Instance;
        void Yes(string key,bool result)=>Check(key,result?1:0,1);
        int T(int l,int n)=>light?l:n;
        async Task Pause(double s)=>await tree.ToSignal(tree.CreateTimer(s),SceneTreeTimer.SignalName.Timeout);
        SaveManager.Instance.Progress.MarkFtueAsComplete("obtain_relic_ftue");
        SaveManager.Instance.Progress.MarkFtueAsComplete("map_select_ftue");
        SaveManager.Instance.Progress.MarkFtueAsComplete("rest_site_ftue");
        if(flags.Contains("map"))new Harmony("pippi.check.festival.map").Patch(AccessTools.Method(typeof(RunManager),"GenerateRooms"),postfix:new HarmonyMethod(typeof(ReplayCheck),nameof(PinFestivalBosses)));
        bool balloonFour=flags.Contains("balloonfour");
        if(balloonFour)PrepareChartPair();
        IReadOnlyList<ModifierModel> modifiers=balloonFour && light
            ? [ModelDb.Modifier<Pippi.PippiCode.Character.PippiLightRules>().ToMutable()] : [];
        var player=Player.CreateForNewRun<PippiCharacter>(UnlockState.all,1);
        var run=await game.StartNewSingleplayerRun(player,false,
            [ModelDb.Act<Overgrowth>(),ModelDb.Act<Hive>(),ModelDb.Act<Glory>()],modifiers,"FESTIVAL",dread?GameMode.Dread:GameMode.Standard,false,flags.Contains("high")?10:0,null);
        SaveManager.Instance.PrefsSave.FastMode=FastModeType.Normal;
        ModType("Settings.PippiAudioSettings").GetProperty("FastSolo")!.SetValue(null,!movie);
        await manager.EnterAct(act,false);
        if(flags.Contains("revised") && dread)run.SetDominion(null);
        SetChallenges(run,(white?64:0)|(dt?2:0)|(flags.Contains("nc")?4:0));
        var me=player.Creature;
        var ctx=new ThrowingPlayerChoiceContext();
        Engine.TimeScale=movie?1:flags.Contains("revised")?6:3.0;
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
            new Harmony("pippi.test.elite.movie").Patch(AccessTools.Method(typeof(NAudioManager),"PlayOneShot",
                [typeof(string),typeof(Dictionary<string,float>),typeof(float)]),
                prefix:new HarmonyMethod(typeof(ReplayCheck),nameof(NativeDrumSound)));
            loggingDrums=true;
        }

        int sounds=0;
        tree.NodeAdded+=child=>{
            if(child is not AudioStreamPlayer audio || audio.Stream==null)return;
            string path=audio.Stream.ResourcePath;
            if(!path.Contains("/audio/monsters/"))return;
            sounds++;
            MarkDrum($"CLIP {Path.GetFileNameWithoutExtension(path)} {path.Split('/')[^2]} {audio.PitchScale:F5} {audio.VolumeDb:F2}");
        };
        if(flags.Contains("pools"))FinalePools();
        if(flags.Contains("map")){
            var enc=run.Act.BossEncounter;
            Yes("native boss",act==1?enc is ChirouFight:enc is TaikoFinalFight);
            Yes("map assets exist",enc.MapNodeAssetPaths.All(path=>ResourceLoader.Exists(path)));
            await Pause(.55);
            var map=NMapScreen.Instance!;
            var marker=(NBossMapPoint)AccessTools.Field(typeof(NMapScreen),"_bossPointNode").GetValue(map)!;
            foreach(string p in new[]{"%PlaceholderImage","%PlaceholderOutline"}){
                var texture=marker.GetNode<TextureRect>(p).Texture;
                ReportLine("MAP ART "+texture.ResourcePath);
                Yes("actual boss map texture",enc.MapNodeAssetPaths.Contains(texture.ResourcePath));
            }
            if(dread){
                Yes("native dominion",act==1?run.Dominion is ChirouDominion:run.Dominion is TaikoDominion);
                if(run.Dominion!=null)ReportLine("DOMINION "+run.Dominion.Description.GetFormattedText());
            }
        }
        await CreatureCmd.SetMaxHp(me,movie?600:5000);
        string room="";
        Creature[] Live()=>me.CombatState!.Enemies.Where(c=>c.IsAlive).ToArray();
        Node2D Body(Creature c)=>c.GetCreatureNode()!.Visuals.GetNode<Node2D>("%Visuals");
        async Task<Creature> Enter<T>(string id) where T:EncounterModel
        {
            room=id;
            if(movie)Engine.TimeScale=3; // Only unshown room setup and teardown.
            await CreatureCmd.Heal(me,me.MaxHp);
            var enc=ModelDb.Encounter<T>().ToMutable();
            var type=enc.RoomType;
            MarkDrum("ENTER "+id);
            // The native Dread bootstrap attaches a dominion before round one
            // when there is no visited map coordinate. Visit the actual starting
            // point first, so an unrelated map boss cannot affect fixture rooms.
            bool isolated=flags.Contains("revised") && dread && !id.EndsWith("field");
            if(isolated){
                if(run.VisitedMapCoords.Count==0)await manager.EnterMapCoordDebug(run.Map.StartingMapPoint.coord,RoomType.RestSite);
                run.SetDominion(null);
            }
            await manager.EnterRoomDebug(type,type==RoomType.Boss?MapPointType.Boss:type==RoomType.Elite?MapPointType.Elite:MapPointType.Monster,enc,false);
            await WaitFor(()=>player.PlayerCombatState?.Phase==PlayerTurnPhase.Play,"entered "+id);
            if(isolated){
                Yes("no external dominion in base fixture",((CombatState)me.CombatState!).Dominion==null);
                Yes("no leaked field power",Live().All(c=>!c.HasPower<RitualPower>() && !c.HasPower<PlatingPower>() && !c.HasPower<RegenPower>()));
            }
            if(movie)Engine.TimeScale=1;
            await Pause(movie?.49:.24);
            MarkDrum("BEGIN "+id);
            foreach(var c in Live()){
                ReportLine($"ACTOR {c.Monster!.Id} {c.Monster.Title.GetFormattedText()} hp={c.MaxHp}");
                if(c.Monster is Ppy)continue;
                Yes("loaded scene",Body(c).HasMethod("contact"));
                Yes("bestiary",c.Monster.GenerateBestiaryMoveList(c.GetCreatureNode()!.Visuals).Count>0);
                foreach(var p in c.Powers.OfType<LateRule>())
                    foreach(var tip in p.HoverTips)Yes("localized",!tip.ToString()!.Contains("MISSING"));
            }
            return Live()[0];
        }
        async Task Force(Creature c,string name)
        {
            var monster=c.Monster!;
            monster.SetMoveImmediate((MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine.MoveState)monster.MoveStateMachine!.States[name+"_MOVE"],true);
            await c.GetCreatureNode()!.RefreshIntents();
            MarkDrum("SETUP "+room+" "+name);
        }
        async Task Turn(string first="",bool miss=false)
        {
            if(movie)Yes("real-time combat",Engine.TimeScale==1);
            int r=me.CombatState!.RoundNumber;
            if(first!="")Yes("expected "+first+" got "+Live()[0].Monster!.NextMove.Id,Live()[0].Monster!.NextMove.Id==first+"_MOVE");
            await Pause(movie?.22:.09);
            if(flags.Contains("still") && System.Environment.GetEnvironmentVariable("PIPPI_ACT4_FRAME_DIR") is {Length:>0} directory)
            {
                await Pause(.46);
                RenderingServer.ForceDraw(false,1.0/60);
                using var shot=tree.Root.GetTexture().GetImage();
                Yes("frame "+room+" "+r,shot!=null && !shot.IsEmpty() && shot.SavePng(Path.Combine(directory,room+"-"+r+".png"))==Error.Ok);
            }
            var expected=new Dictionary<Creature,(int count,int total)>();
            foreach(var c in Live()){
                var attacks=c.GetCreatureNode()!.IntentContainer.GetChildren().OfType<NIntent>()
                    .Select(n=>(AbstractIntent)AccessTools.Field(typeof(NIntent),"_intent").GetValue(n)!).OfType<AttackIntent>().ToArray();
                var values=(attacks.Sum(a=>a.Repeats),attacks.Sum(a=>{
                    if(miss && a.GetType().Name=="ConditionalPoint"){
                        var label=a.GetIntentLabel([me],c).GetFormattedText();
                        ReportLine("conditional echo "+label);return int.Parse(label.Split('/')[0]);
                    }
                    return a.GetTotalDamage([me],c);
                }));
                ReportLine($"FORECAST {room} {r} {c.Monster!.NextMove.Id} {values}");
                expected.Add(c,values);
                MarkDrum($"INTENT {room} {r} {c.Monster!.Id} {c.Monster.NextMove.Id} {values}");
            }
            var history=CombatManager.Instance.History;
            DamageReceivedEntry? prev=null;
            var dealt=new List<DamageReceivedEntry>();
            void Watch(){
                if(history.Entries.LastOrDefault() is not DamageReceivedEntry e || ReferenceEquals(prev,e) || e.Receiver!=me || e.Dealer==null || !expected.ContainsKey(e.Dealer))return;
                prev=e;dealt.Add(e);
                MarkDrum($"DAMAGE {room} {r} {e.Dealer.Monster!.Id} {e.Result.TotalDamage}");
            }
            MarkDrum($"TURN {room} {r}");
            history.Changed+=Watch;
            try{
                CombatManager.Instance.SetReadyToEndTurn(player,canBackOut:false);
                await WaitFor(()=>player.PlayerCombatState?.TurnNumber>r && player.PlayerCombatState.Phase==PlayerTurnPhase.Play,"next "+room+" "+r);
            }finally{history.Changed-=Watch;}
            foreach(var (c,v) in expected){
                var hits=dealt.Where(e=>e.Dealer==c).ToArray();
                Check("intent count "+room+" "+r,hits.Length,v.count);
                Check("intent damage "+room+" "+r,hits.Sum(e=>e.Result.TotalDamage),v.total);
            }
            MarkDrum($"RESOLVED {room} {r}");
        }
        async Task<T> AddHand<T>() where T:CardModel
        {
            var card=me.CombatState!.CreateCard<T>(player);
            await CardPileCmd.AddGeneratedCardToCombat(card,PileType.Hand,player);
            return card;
        }
        int Price(CardModel card)=>card.EnergyCost.GetWithModifiers(CostModifiers.All);
        async Task Card<T>(Creature? c=null) where T:CardModel
        {
            var hand=player.PlayerCombatState!.Hand;
            var card=hand.Cards.OfType<T>().FirstOrDefault();
            if(card==null){
                card=me.CombatState!.CreateCard<T>(player);
                await CardPileCmd.AddGeneratedCardToCombat(card,PileType.Hand,player);
            }
            if(!card.CanPlay())await PlayerCmd.GainEnergy(5,player);
            await Pause(.12);
            var action=new PlayCardAction(card,c);
            manager.ActionQueueSynchronizer.RequestEnqueue(action);
            await WaitFor(()=>action.State.ToString() is "Finished" or "Canceled","play "+typeof(T).Name);
            Yes("card played",action.State.ToString()=="Finished");
            await Pause(.14);
        }
        async Task AimAt(Creature enemy,CardModel card,int expected,int original)
        {
            var hand=NCombatRoom.Instance!.Ui.Hand;
            await Pause(.28);
            var holder=(NHandCardHolder)hand.GetCardHolder(card)!;
            var pos=holder.Position;var scale=holder.Scale;
            var input=NControllerCardPlay.Create(holder);hand.AddChild(input);
            var node=enemy.GetCreatureNode()!;
            var target=NTargetManager.Instance;
            var before=enemy.Monster!.NextMove;
            int Total()=>node.IntentContainer.GetChildren().OfType<NIntent>()
                .Select(n=>(AbstractIntent)AccessTools.Field(typeof(NIntent),"_intent").GetValue(n)!)
                .OfType<AttackIntent>().Sum(a=>a.GetTotalDamage([me],enemy));
            var on=Callable.From(AccessTools.Method(typeof(NCardPlay),"OnCreatureHover")
                .CreateDelegate<Action<MegaCrit.Sts2.Core.Nodes.Combat.NCreature>>(input));
            var off=Callable.From(AccessTools.Method(typeof(NCardPlay),"OnCreatureUnhover")
                .CreateDelegate<Action<MegaCrit.Sts2.Core.Nodes.Combat.NCreature>>(input));
            target.Connect(NTargetManager.SignalName.CreatureHovered,on);
            target.Connect(NTargetManager.SignalName.CreatureUnhovered,off);
            try {
                AccessTools.Method(typeof(NCardPlay),"CenterCard").Invoke(input,null);
                await Pause(.12);
                target.StartTargeting(TargetType.AnyEnemy,holder.CardNode!,TargetMode.Controller,null,null);
                target.OnNodeHovered(node);
                await Pause(.35);
                Check("hover damage",Total(),expected);
                target.OnNodeUnhovered(node);target.CancelTargeting();
                await Pause(.35);
                Check("restored damage",Total(),original);
                Yes("forecast doesn't commit",ReferenceEquals(before,enemy.Monster.NextMove));
            } finally {
                if(target.IsConnected(NTargetManager.SignalName.CreatureHovered,on))target.Disconnect(NTargetManager.SignalName.CreatureHovered,on);
                if(target.IsConnected(NTargetManager.SignalName.CreatureUnhovered,off))target.Disconnect(NTargetManager.SignalName.CreatureUnhovered,off);
                if(GodotObject.IsInstanceValid(input))input.QueueFree();
                if(GodotObject.IsInstanceValid(holder)){holder.SetTargetPosition(pos);holder.SetTargetScale(scale);}
            }
        }
        async Task Finish(){
            MarkDrum("FINISH "+room);
            if(movie)Engine.TimeScale=3;
            // End on a queued player action so the normal victory check runs.
            foreach(var c in Live().Skip(1).Reverse())if(c.IsAlive)await CreatureCmd.Kill(c);
            var last=Live().First();
            if(last.Block>0)await CreatureCmd.LoseBlock(ctx,last,last.Block,me);
            await CreatureCmd.SetCurrentHp(last,1);
            await Card<StrikePippi>(last);
            await WaitFor(()=>!CombatManager.Instance.IsInProgress,"won "+room);
            await Pause(movie?.94:.47);
            MarkDrum("END "+room);
        }
        if(flags.Contains("monsterwords")){
            await CheckMonsterWords(manager,run,player,light,white,
                async name=>{room=name;await Finish();},
                async target=>{await CreatureCmd.SetCurrentHp(target,1);await Card<StrikePippi>(target);});
            return;
        }
        if(flags.Contains("bosswords")){
            await CheckBossWords(manager,player,light,white,async name=>{room=name;await Finish();});
            return;
        }
        int balloonBonus=(white?30:0)+(dread?18:0);
        if(balloonFour){
            // The extra seats have no local input to leave a multiplayer rest site.
            if(run.VisitedMapCoords.Count==0)run.AddVisitedMapCoord(run.Map.StartingMapPoint.coord);
            var drum=await Enter<TaikoFinalFight>("balloonfour");
            Check("active seats",run.Players.Count,4);
            if(light && dread && !white && flags.Contains("high"))Check("A10 boss HP",drum.MaxHp,3952);
            var inflate=AccessTools.Method(typeof(Taikonator),"PreparePracticeBalloon");
            int Hits()=>drum.Monster!.NextMove.Intents.OfType<AttackIntent>().Single().Repeats;
            int Left(){
                var values=Body(drum).Get("values").AsInt32Array();
                return values[0]-values[1];
            }
            Task Hit(int seat,int damage)=>CreatureCmd.Damage(ctx,new[]{drum},damage,
                ValueProp.Unpowered|ValueProp.Unblockable,run.Players[seat].Creature,null,null);
            int[] perSeat=[T(96,168),T(114,198),T(132,228)];
            for(int i=0;i<perSeat.Length;i++){
                await CreatureCmd.SetCurrentHp(drum,drum.MaxHp*(3-i)/3);
                await (Task)inflate.Invoke(drum.Monster,null)!;
                await Force(drum,"CRUSH");
                int goal=4*(perSeat[i]+balloonBonus);
                Check($"gear {i+1} shared balloon",Left(),goal);
                for(int seat=0;seat<4;seat++)await Hit(seat,goal/4-(seat==3?1:0));
                Check($"remaining after {goal-1}",Left(),1);
                Check($"punches at {goal-1}",Hits(),2);
                await Hit(3,1);
                Check($"remaining at {goal}",Left(),0);
                Check($"punches at {goal}",Hits(),1);
                Yes("balloon power removed",!drum.HasPower<DrumBalloonPower>());
            }
            return;
        }
        foreach(string id in suite.Split('-')){
            Creature b;
            switch(id){
                case "serpent":
                    b=await Enter<ReturnSerpentWeak>(id);
                    await Turn("SLIDE");await Turn("REVERSE");
                    Check("no permanent coil strength",b.GetPowerAmount<StrengthPower>(),0);
                    await Turn("BITE");break;
                case "nest":
                    b=await Enter<SliderNest>(id);
                    await Turn();await Turn();await Turn();
                    await CreatureCmd.Kill(Live().Single(c=>c.Monster is ReturnSerpent));
                    Yes("only bounce without serpent",Live().All(c=>c.Monster!.NextMove.Id=="BOUNCE_MOVE"));
                    await Turn();await Turn();break;
                case "band":
                    b=await Enter<HitSoundBand>(id);
                    Check("three in band",Live().Length,3);
                    await Turn();await Turn();await Turn();break;
                case "twodrums":
                    b=await Enter<DrumBeastPair>(id);
                    await Turn();
                    Yes("early blue guard",Live().Single(c=>c.Monster is RedDrumBeast).Block>0);
                    await Turn();await Turn();break;
                case "orange":
                    b=await Enter<FruitPack>(id);
                    var orange=Live().Single(c=>c.Monster!.NextMove.Id=="CLIMB_MOVE");
                    await Turn();
                    var cherry=Live().Single(c=>c.Monster is DashCherry);
                    Check("linked dive",cherry.Monster!.NextMove.Intents.OfType<AttackIntent>().Single().Repeats,2);
                    await CreatureCmd.Kill(orange);
                    Check("unlinked dive",cherry.Monster.NextMove.Intents.OfType<AttackIntent>().Single().Repeats,1);
                    await Turn();break;
                case "banana":
                    b=await Enter<BananaRain>(id);
                    Check("staggered bananas",Live().Count(c=>c.Monster!.NextMove.Id=="RAIN_MOVE"),1);
                    await Turn();
                    int oldBlock=me.Block;
                    await CreatureCmd.Kill(b);
                    Check("death block",me.Block-oldBlock,T(13,17));
                    await Turn();break;
                case "giant":
                    b=await Enter<BigDrumDuo>(id);
                    await Turn();
                    await CreatureCmd.Kill(Live().Single(c=>c.Monster is not FestivalDrum));
                    Check("no duo accent",Live().Single().Monster!.NextMove.Intents.OfType<AttackIntent>().Single().Repeats,1);
                    await Turn();await Turn();break;
                case "zx":
                    b=await Enter<KeyPair>(id);
                    await Turn();
                    await CreatureCmd.Kill(Live().Single(c=>c.Monster is ZKey));
                    await Turn("PRESS");await Turn("RELEASE");await Turn("PRESS");break;
                case "aimhold":
                    b=await Enter<NotePair>(id);
                    b=Live().Single(c=>c.Monster is LongNote);
                    await Turn();
                    var breaker=await AddHand<StrikeIronclad>();
                    breaker.DynamicVars.Damage.BaseValue=b.Block+1;
                    await AimAt(b,breaker,T(12,17),T(30,42));
                    Yes("holding after cancel",b.HasPower<HoldNotePower>());
                    await Card<StrikeIronclad>(b);
                    Yes("hold broken",!b.HasPower<HoldNotePower>());
                    await Turn();
                    break;
                case "aimlane":
                    b=await Enter<FourKeys>(id);
                    var killer=await AddHand<StrikeIronclad>();killer.DynamicVars.Damage.BaseValue=250;
                    Check("two active lanes",Body(b).Get("values").AsInt32Array()[3],T(28,40));
                    await AimAt(b,killer,0,T(14,20));
                    await Card<StrikeIronclad>(b);
                    await Pause(.35);
                    Check("one lane left this row",Body(Live()[0]).Get("values").AsInt32Array()[3],T(14,20));
                    await Turn();break;
                case "aimstack":
                    b=await Enter<StackedBugFight>(id);
                    await AimAt(b,await AddHand<StrikeIronclad>(),3*T(4,5),4*T(4,5));
                    await Card<StrikeIronclad>(b);
                    Check("one disk lost",b.GetPowerAmount<CircleStackPower>(),3);
                    await Turn();break;
                case "knots":
                    b=await Enter<RattleOniFight>(id);
                    await Card<StrikePippi>(b);await Card<StrikePippi>(b);await Card<DefendPippi>();
                    await Turn("OPENING");
                    await Card<StrikePippi>(b);
                    await Turn("ROLL");
                    Check("two knots",b.Monster!.NextMove.Intents.OfType<AttackIntent>().Single().Repeats,3);
                    await Card<DefendPippi>();await Card<DefendPippi>();
                    Check("capped after same color",b.Monster!.NextMove.Intents.OfType<AttackIntent>().Single().Repeats,2);
                    await Turn("FINISH");break;
                case "revive":
                    b=await Enter<GraveyardPair>(id);
                    var friend=Live()[1];
                    await CreatureCmd.Kill(friend);
                    Check("no instant return",Live().Length,1);
                    await Turn();
                    Check("one warning turn",Live().Length,1);
                    await Turn("RETURN");
                    Check("partner returns",Live().Length,2);
                    Yes("only once",Live().All(c=>!c.HasPower<GraveUpdatePower>()));
                    break;
                case "fourlife":
                    b=await Enter<PpyEncounter>(id);
                    var boss=(Ppy)b.Monster!;
                    Task HitBoss(int damage)=>CreatureCmd.Damage(ctx,new[]{b},damage,
                        ValueProp.Unpowered|ValueProp.Unblockable,me,null,null);
                    async Task EndBeat(string move){
                        var t=player.PlayerCombatState!.TurnNumber;
                        CombatManager.Instance.SetReadyToEndTurn(player,canBackOut:false);
                        await WaitFor(()=>player.PlayerCombatState is {Phase:PlayerTurnPhase.Play} pc &&
                            pc.TurnNumber>t,"phase turn "+move);
                        ReportLine("PPY "+boss.NextMove.Id);
                        Yes("next "+move,boss.NextMove.Id==move);
                    }
                    Yes("first life marks a card",b.HasPower<PpyTimingPower>() && !b.HasPower<PpyBanPower>());
                    await EndBeat("CALIBRATE");
                    Check("no missed beat strength",b.GetPowerAmount<StrengthPower>(),0);
                    await EndBeat("WARMUP_STREAM");
                    Yes("no opening debuffs",!me.HasPower<VulnerablePower>()&&!me.HasPower<FrailPower>()&&!me.HasPower<WeakPower>());
                    await HitBoss(99999);await EndBeat("TIMING_OPEN");
                    Yes("empty replay rests",boss.NextMove.Intents.Single() is StunIntent);
                    Yes("first life clears",!b.HasPower<PpyTimingPower>() && !b.HasPower<PpyBanPower>());
                    await EndBeat("TIMING_STREAM");
                    await EndBeat("REPLAY");
                    await Card<StrikePippi>(b);
                    var iron=await AddHand<StrikeIronclad>();
                    iron.DynamicVars.Damage.BaseValue=52;
                    await Card<StrikeIronclad>(b);
                    await Card<DefendPippi>();
                    var echo=boss.NextMove.Intents.OfType<AttackIntent>().Single();
                    var copied=echo.GetTotalDamage([me],b);
                    Check("replay selected last attack",copied,5);
                    int hp=me.CurrentHp,block=me.Block;
                    await EndBeat("TIMING_HEAVY");
                    Check("replay matches intent",hp-me.CurrentHp,Math.Max(0,copied-block));
                    await HitBoss(99999);await EndBeat("SPIN_OPEN");await EndBeat("SPIN_ACCELERATE");
                    int unit=(int)Math.Ceiling(b.MaxHp*(light?.12m:.15m));
                    Check("first spin threshold",b.GetPower<PpySpinnerPower>()!.DisplayAmount,unit*3);
                    await HitBoss(4*unit);
                    Yes("one hit crosses both",!b.HasPower<PpySpinnerPower>());
                    await EndBeat("SPIN_FINISH");
                    Yes("both canceled",boss.NextMove.Intents.Single() is StunIntent);
                    await EndBeat("SPIN_HEAVY");
                    await HitBoss(99999);await EndBeat("RANK_OPEN");await EndBeat("RANK_STREAM");
                    Yes("no shell or drain",!b.HasPower<HardenedShellPower>()&&!b.HasPower<PpyComboDrainPower>());
                    Check("earlier life top attack gets +1",Price(await AddHand<StrikeIronclad>()),2);
                    Check("others unchanged",Price(await AddHand<StrikePippi>()),1);
                    await EndBeat("UNBAN");
                    Check("expiry",Price(await AddHand<StrikeIronclad>()),1);
                    // Victory is checked at the end of a queued player action.
                    if(b.Block>0)await CreatureCmd.LoseBlock(ctx,b,b.Block,me);
                    await CreatureCmd.SetCurrentHp(b,1);
                    await Card<StrikePippi>(b);
                    await WaitFor(()=>!CombatManager.Instance.IsInProgress,"fourth defeat");
                    return;
                case "airprice":
                {
                    b = await Enter<OffsetFight>(id);
                    var piles = player.PlayerCombatState!;
                    await CreatureCmd.SetMaxHp(b, 1800);
                    await CreatureCmd.Heal(b, 1800);
                    var air = await AddHand<CantDefeatAirman>();
                    async Task FillTo(int n)
                    {
                        while (piles.Hand.Cards.Count > n)
                            await CardPileCmd.Add(piles.Hand.Cards.First(c => c != air), PileType.Discard);
                        while (piles.Hand.Cards.Count < n) await AddHand<DefendPippi>();
                        await Pause(.12);
                    }
                    await FillTo(7);
                    await RelicCmd.Obtain<Pippi.PippiCode.Ancients.FullPlatter>(player);
                    await PlayerCmd.SetEnergy(0, player);
                    Check("7 cards still cost 1", Price(air), 1);
                    Yes("7 cards cannot start at zero energy", !air.CanPlay());
                    Check("damage per hit", air.DynamicVars.Damage.IntValue, T(6,10));
                    await FillTo(8);
                    Check("8 cards respect mode discount", Price(air), T(0,1));
                    if (!light) await PlayerCmd.SetEnergy(1,player);
                    Yes("first play allowed",air.CanPlay());
                    await Card<CantDefeatAirman>(b);
                    Yes("survivor sends Airman to top", piles.DrawPile.Cards.FirstOrDefault()==air);
                    Yes("cannot immediately replay Airman", !piles.Hand.Cards.Contains(air));
                    await FillTo(7);
                    await CardPileCmd.Draw(ctx, 1, player);
                    Yes("draw retrieves the exact card", air.Pile==piles.Hand);
                    CardCmd.Upgrade(air);
                    Check("upgraded damage per hit", air.DynamicVars.Damage.IntValue, T(8,14));
                    air.BaseReplayCount=1;
                    await Card<CantDefeatAirman>(b);
                    Yes("replay moves once on final hit",piles.DrawPile.Cards.First()==air && piles.DrawPile.Cards.Count(c=>c==air)==1);
                    await FillTo(6);
                    await CardPileCmd.Draw(ctx, 1, player);
                    air.BaseReplayCount=0;
                    air.AddKeyword(CardKeyword.Exhaust);
                    await Card<CantDefeatAirman>(b);
                    Yes("an external Exhaust still wins",air.Pile==piles.ExhaustPile);
                    break;
                }
                case "commandfx":
                {
                    var permanent = run.CreateCard<BlueZenith>(player);
                    await CardPileCmd.Add(permanent,PileType.Deck);
                    b=await Enter<OffsetFight>(id);
                    Engine.TimeScale=1;
                    var state=player.PlayerCombatState!;
                    var power=state.AllCards.OfType<BlueZenith>().Single(x=>x.DeckVersion==permanent);
                    if(power.Pile!=state.Hand)await CardPileCmd.Add(power,PileType.Hand);
                    var hud=NCombatRoom.Instance!.Ui;
                    int deckSize=player.Deck.Cards.Count;
                    int red=0, gold=0, images=0, marks=0;
                    var inspected=new HashSet<ulong>();
                    void Capture()
                    {
                        var fx=hud.GetNodeOrNull<Node2D>("PippiSongDelete");
                        if(fx==null||!fx.HasMethod("sample")||fx.Get("elapsed").AsDouble()<.203||
                            !inspected.Add(fx.GetInstanceId()))return;
                        bool purge=fx.Get("is_purge").AsBool();
                        if(purge)gold++;else red++;
                        if(fx.Get("deck_lock").AsGodotObject()!=null)marks++;
                        string caption=fx.Get("card_title").AsString();
                        ReportLine($"COMMAND {caption} purge={purge} deck={player.Deck.Cards.Count}");
                        Yes("live title",caption==(purge ? power.Title : ModelDb.Card<NoFailMod>().Title));
                        if(DisplayServer.GetName()=="headless" || !flags.Contains("proof"))return;
                        foreach (var face in tree.Root.FindChildren("*","",true,false)
                            .OfType<MegaCrit.Sts2.Core.Nodes.Cards.NCard>()
                            .Where(n=>n.Model is BlueZenith && n.GetViewport()==tree.Root))
                            ReportLine($"POWER VIEW {face.GetPath()} visible={face.IsVisibleInTree()} pos={face.GlobalPosition} scale={face.Scale}");
                        RenderingServer.ForceDraw(false,1.0/60);
                        using var frame=tree.Root.GetTexture().GetImage();
                        if(frame.SavePng(Path.Combine(Path.GetDirectoryName(Report!)!,purge?"deck.png":"delete.png"))==Error.Ok)images++;
                    }
                    tree.ProcessFrame+=Capture;
                    try
                    {
                        var single=await AddHand<NoFailMod>();
                        single.BaseReplayCount=1;
                        await Card<NoFailMod>();
                        await Pause(.8);
                        Check("one command per replay series",red,1);
                        Yes("Delete skips Exhaust",single.Pile==null && !state.ExhaustPile.Cards.Contains(single));
                        Check("Delete leaves deck intact",player.Deck.Cards.Count,deckSize);
                        var fightType=ModType("Character.PippiFight");
                        var fightState=AccessTools.Method(fightType,"For").Invoke(null,[me]);
                        AccessTools.Property(fightType,"Combo").SetValue(fightState,1200);
                        await Card<BlueZenith>();
                        await Pause(1);
                        Check("one permanent command",gold,1);
                        Check("deck count highlighted once",marks,1);
                        Yes("exact original gone",!player.Deck.Cards.Contains(permanent));
                        Check("one original removed",player.Deck.Cards.Count,deckSize-1);
                        var temporary=await AddHand<BlueZenith>();
                        await Card<BlueZenith>();
                        await Pause(1);
                        Yes("temporary power resolved",temporary.Pile==null);
                        Check("temporary card does not touch deck",player.Deck.Cards.Count,deckSize-1);
                        Check("no false positive",gold+red,2);
                        Yes("command cleaned up",hud.GetNodeOrNull<Node>("PippiSongDelete")==null);
                        if(flags.Contains("proof")) Check("captured both commands",images,2);
                    }
                    finally { tree.ProcessFrame-=Capture; Engine.TimeScale=6; }
                    break;
                }
                case "timingtitle":
                {
                    b=await Enter<PpyEncounter>(id);
                    var timing=b.GetPower<PpyTimingPower>()!;
                    var tip=timing.HoverTips.OfType<MegaCrit.Sts2.Core.HoverTips.HoverTip>().First();
                    ReportLine("TIMING "+tip.Title+" "+tip.Description);
                    Yes("plain timing title",tip.Title=="300");
                    Yes("timing body retains bonus",tip.Description.Contains("20%")&&!tip.Description.Contains("{Beat}"));
                    return;
                }
                case "deletefx":
                    b=await Enter<OffsetFight>(id);
                    var ui=NCombatRoom.Instance!.Ui;
                    var song=await AddHand<TheUnforgiving>();
                    song.BaseReplayCount=1;
                    int presentations=0, shown=0;
                    double lastTick=0, largestStep=0;
                    void SampleSong(){
                        if(ui.GetNodeOrNull<Node>("PippiSongDelete") is not { } fx) return;
                        double now = fx.Get("elapsed").AsDouble();
                        largestStep = Math.Max(largestStep, now - lastTick);
                        lastTick = now;
                        shown++;
                    }
                    string[] list=[];
                    void Observe(Node view){
                        if(view.Name!="PippiSongDelete")return;
                        presentations++;
                        Callable.From(()=>{
                            if(!GodotObject.IsInstanceValid(view))return;
                            list=view.Get("songs").AsGodotArray().Select(v=>v.AsGodotArray()[0].AsString()).ToArray();
                            ReportLine("CHARTS "+string.Join(" / ",list));
                        }).CallDeferred();
                    }
                    ui.ChildEnteredTree+=Observe;
                    tree.ProcessFrame+=SampleSong;
                    try {
                        await CardCmd.Exhaust(ctx,await AddHand<DefendPippi>());
                        Check("ordinary exhaust has no delete",presentations,0);
                        await Card<TheUnforgiving>();
                        // The test client accelerates the game clock. Bound visual cleanup
                        // in real time and count the frames actually presented.
                        ulong deadline = Time.GetTicksMsec() + 3000;
                        while (Time.GetTicksMsec() < deadline && (presentations == 0 || ui.GetNodeOrNull<Node>("PippiSongDelete") != null))
                            await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
                        ReportLine($"SONG FX shown={shown} elapsed={lastTick:F3} step={largestStep:F3}");
                        Yes("Visible through the last cue",shown >= 20 && lastTick >= .98);
                        Yes("No stall consumes the animation",largestStep <= .051);
                        Check("one deletion",presentations,1);
                        Check("distinct songs",list.Distinct().Count(),3);
                        Yes("own track",list.FirstOrDefault()?.Contains("unforgiving",StringComparison.OrdinalIgnoreCase)==true);
                        Yes("deleted in either mode",song.Pile==null);
                        Yes("removed overlay",ui.GetNodeOrNull<Node>("PippiSongDelete")==null);
                        await WaitFor(()=>player.PlayerCombatState?.Phase==PlayerTurnPhase.Play,"after end turn");
                    } finally {ui.ChildEnteredTree-=Observe; tree.ProcessFrame-=SampleSong;}
                    break;
                case "menufield":
                {
                    run.SetDominion(ModelDb.Dominion<MainMenuDominion>());
                    b=await Enter<NotePair>(id);
                    int heal=white?18:T(8,15);
                    string text=run.Dominion!.Description.GetFormattedText();
                    ReportLine(text);
                    Yes("regen tooltip",text.Contains(heal.ToString()) && text.Contains("再生"));
                    foreach(var c in Live())Check("opening regen",c.GetPowerAmount<RegenPower>(),heal);
                    await CreatureCmd.SetCurrentHp(b,b.MaxHp-40);
                    await Turn();Check("first heal",b.MaxHp-b.CurrentHp,40-heal);
                    Check("regen only once",b.GetPowerAmount<RegenPower>(),heal-1);
                    await Turn();Check("second heal",b.MaxHp-b.CurrentHp,41-2*heal);
                    Check("regen decay",b.GetPowerAmount<RegenPower>(),heal-2);
                    run.SetDominion(null);break;
                }
                case "gemfield":
                {
                    run.SetDominion(ModelDb.Dominion<ChirouDominion>());
                    b=await Enter<NotePair>(id);
                    int plate=white?5:T(2,3);
                    string text=run.Dominion!.Description.GetFormattedText();
                    ReportLine(text);
                    Yes("plating tooltip",text.Contains(plate.ToString()) && text.Contains("覆甲"));
                    foreach(var c in Live())Check("opening plating",c.GetPowerAmount<PlatingPower>(),plate);
                    await Turn();
                    Check("plating grants block",b.Block,plate);
                    Check("second plating",b.GetPowerAmount<PlatingPower>(),2*plate);
                    await Turn();Check("next block with decay",b.Block,2*plate-1);
                    Check("third plating",b.GetPowerAmount<PlatingPower>(),3*plate-1);
                    run.SetDominion(null);break;
                }
                case "drumfield":
                {
                    run.SetDominion(ModelDb.Dominion<TaikoDominion>());
                    b=await Enter<NotePair>(id);
                    string text=run.Dominion!.Description.GetFormattedText();ReportLine(text);
                    Yes("ritual tooltip",text.Contains("仪式"));
                    int ritual=0,strength=0;
                    for(int round=1;round<=5;round++){
                        if(white || round==1 || round==3 || !light&&round==2)ritual++;
                        foreach(var c in Live())Check("ritual stacks "+round,c.GetPowerAmount<RitualPower>(),ritual);
                        await Turn();strength+=ritual;
                        foreach(var c in Live())Check("ritual total strength "+round,c.GetPowerAmount<StrengthPower>(),strength);
                    }
                    run.SetDominion(null);break;
                }
                case "overlap":
                    b=await Enter<OuendanFight>(id);
                    await CreatureCmd.Stun(b);
                    await CreatureCmd.SetCurrentHp(b,b.MaxHp/2);
                    await Turn();await Turn("THREE");await Turn("THREE_MORE");break;
                case "stuncursor":
                    b=await Enter<GhostCursorFight>(id);
                    await Turn("POINT");await Turn("STREAM");
                    int heldFire=Body(b).Get("progress").AsInt32();
                    await CreatureCmd.Stun(b);await Turn();
                    Check("stun retains flames",Body(b).Get("progress").AsInt32(),heldFire);
                    await Turn("FINALE");break;
                case "drumnew":
                case "drumloose":
                    b=await Enter<RattleOniFight>(id);
                    await Card<DefendPippi>();await Card<StrikePippi>(b);await Card<DefendPippi>();
                    await Turn("OPENING");
                    await Card<StrikePippi>(b);await Card<DefendPippi>();await Card<StrikePippi>(b);
                    await Turn("ROLL");
                    Check("Dazed drawn",player.PlayerCombatState!.Hand.Cards.OfType<Dazed>().Count(),white?2:1);
                    Yes("tied",Body(b).Get("tangled").AsBool());
                    int original=Body(b).Get("remaining").AsInt32();
                    AccessTools.Method(typeof(RattleOni),"Aim").Invoke(b.Monster,[CardType.Attack]);
                    await Pause(.08);
                    Check("hover loosens only the preview",Body(b).Get("remaining").AsInt32(),1);
                    AccessTools.Method(typeof(RattleOni),"Aim").Invoke(b.Monster,[null]);
                    Check("cancel restores",Body(b).Get("remaining").AsInt32(),original);
                    await Card<DefendPippi>();await Card<DefendPippi>();
                    Yes("loosened",!Body(b).Get("tangled").AsBool());
                    if(id=="drumnew"){await Card<StrikePippi>(b);Yes("retied",Body(b).Get("tangled").AsBool());}
                    await Turn("FINISH");Check("drum strength",b.GetPowerAmount<StrengthPower>(),T(2,3));
                    await Turn("OPENING");break;
                case "menunew":
                    b=await Enter<MainMenuEncounter>(id);
                    await Turn(dread?"EDIT":"PLAY");await Turn(dread?"OPTIONS":"EDIT");await Turn(dread?"PLAY":"OPTIONS");
                    Check("locked Exit",Body(b).Get("row").AsInt32(),3);
                    await Card<StrikePippi>(b);await Turn("EXIT");
                    Check("Exit strength",b.GetPowerAmount<StrengthPower>(),T(2,3)+(dread?1:0));
                    await Card<StrikePippi>(b);await Turn("EDIT");
                    await Turn("OPTIONS");await Turn("PLAY");await Turn("EXIT");break;
                case "cursornew":
                case "cursorblock":
                    b=await Enter<GhostCursorFight>(id);
                    await CreatureCmd.GainBlock(me,300,ValueProp.Unpowered,null,fast:true);
                    await Turn("POINT");await CreatureCmd.GainBlock(me,300,ValueProp.Unpowered,null,fast:true);
                    await Turn("STREAM");
                    int fire=Body(b).Get("progress").AsInt32();
                    Check("fully blocked stream",fire,0);
                    await Turn("FINALE");
                    Check("no strength for finale",b.GetPowerAmount<StrengthPower>(),0);
                    await Turn("POINT");
                    if(id=="cursornew"){
                        if(me.Block>0)await CreatureCmd.LoseBlock(ctx,me,me.Block,null);
                        await CreatureCmd.GainBlock(me,T(5,7),ValueProp.Unpowered,null,fast:true);
                        await Turn("STREAM");
                        Check("only leaked hits",Body(b).Get("progress").AsInt32(),white?3:2);
                        await Turn("FINALE");
                        Check("leaks reset",Body(b).Get("progress").AsInt32(),0);
                    }
                    break;
                case "denied":
                    b=await Enter<HungryPlatterFight>(id);
                    await CreatureCmd.Kill(Live()[1]);await Turn("CATCH");await Turn("POUNCE");await Turn("TOSS");
                    Check("fresh cherry",Live().Length,2);
                    await Turn("CATCH");await Turn("POUNCE");break;
                case "solokey":
                    b=await Enter<FourKeys>(id);await Turn("ROW_1");
                    foreach(var c in Live().Where(c=>c.Monster is not GuardF).ToArray())await CreatureCmd.Kill(c);
                    await Turn("ROW_2");await Turn("ROW_3");await Turn("ROW_4");await Turn("ROW_5");break;
                case "bownew":
                    b=await Enter<OuendanFight>(id);await Turn("STOMP");await Turn("CLAP");
                    await Turn("SHOUT");await Turn("STOMP");await Turn("CLAP");
                    await CreatureCmd.SetCurrentHp(b,b.MaxHp/2);
                    await Turn("BOW");await Turn("THREE");await Turn("THREE_MORE");await Turn("SEVEN");await Turn("LAST");
                    Check("kept previous strength",b.GetPowerAmount<StrengthPower>(),2*T(2,3));break;
                case "agentnew":
                    b=await Enter<AgentsFight>(id);
                    var rig=Body(b).Get("live_body").As<Node2D>();
                    var pieces=rig.FindChildren("*","Node2D",true,false).OfType<Node2D>()
                        .Where(n=>n is Sprite2D or Polygon2D).ToArray();
                    Check("agent live cutouts, open palm and mic",pieces.Length,17);
                    Yes("agent on combat plane",rig.IsVisibleInTree() && rig.ZIndex==0 &&
                        rig.FindChildren("*","Node2D",true,false).OfType<Node2D>().All(n=>n.ZIndex==0));
                    Check("agent visible cutouts",pieces.Count(n=>n.IsVisibleInTree()),16);
                    if (DisplayServer.GetName()!="headless")
                    {
                        await tree.ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
                        using var shot=tree.Root.GetTexture().GetImage();
                        var folder=System.IO.Path.GetDirectoryName(System.Environment.GetEnvironmentVariable("PIPPI_REPLAY_REPORT"))!;
                        Yes("agent screenshot",shot.SavePng(System.IO.Path.Combine(folder,"agent.png"))==Error.Ok);
                    }
                    await Turn("POINT");await Turn("DANCE");
                    for(int i=0;i<(white?4:3);i++)await Card<DefendPippi>();
                    Check("pose lit",Body(b).Get("values").AsInt32Array()[1],white?4:3);
                    var chaseUI=NCombatRoom.Instance!.Ui.Hand;
                    var picked=await AddHand<StrikeIronclad>();
                    await Pause(.22);
                    int Attacks()=>b.GetCreatureNode()!.IntentContainer.GetChildren().OfType<NIntent>()
                        .Count(n=>AccessTools.Field(typeof(NIntent),"_intent").GetValue(n) is AttackIntent);
                    Check("perfect pose leaves main hit",Attacks(),1);
                    var drag=NControllerCardPlay.Create((NHandCardHolder)chaseUI.GetCardHolder(picked)!);
                    chaseUI.AddChild(drag);await Pause(.22);
                    Check("preview breaking pose",Attacks(),2);
                    drag.QueueFree();await Pause(.25);
                    Check("putting it back keeps pose",Attacks(),1);
                    await Turn("POSE");Check("no pose growth",b.GetPowerAmount<StrengthPower>(),0);
                    await Turn("POINT");await Turn("DANCE");await Turn("POSE");break;
                case "gemnew":
                    b=await Enter<ChirouFight>(id);await Turn("DON");await Turn("RIM");await Turn("CUT");
                    var gems=Body(b).Get("values").AsInt32Array();
                    await CreatureCmd.SetCurrentHp(b,b.MaxHp/2);
                    Check("locked gems",Body(b).Get("values").AsInt32Array()[0],white||light?4:3);
                    if(light && !white)Check("first cut block",b.Block,50);
                    var attackA=await AddHand<StrikePippi>();var attackB=await AddHand<StrikePippi>();
                    var defense=await AddHand<DefendPippi>();
                    Check("two attacks at zero",Price(attackA)+Price(attackB),0);
                    Check("skill unchanged",Price(defense),1);
                    await Card<DefendPippi>();
                    Check("wrong type preserves first gem",Body(b).Get("values").AsInt32Array()[1],0);
                    int energy=player.PlayerCombatState!.Energy;
                    await Card<StrikePippi>(b);
                    Check("charged shown price",player.PlayerCombatState!.Energy,energy);
                    Check("other strike restored",Price(attackB),1);
                    var newSkill=await AddHand<DefendPippi>();
                    Check("new card follows gem",Price(newSkill),0);
                    await Card<DefendPippi>();
                    Check("strike now free",Price(attackB),0);
                    for(int i=2;i<gems[0];i++)
                        if((gems[3]&(1<<i))==0)await Card<StrikePippi>(b);else await Card<DefendPippi>();
                    Yes("gems removed",!b.HasPower<GemJudgementPower>());
                    if(light && !white)Check("mistake still counts after all notes",b.Monster!.NextMove.Intents.OfType<AttackIntent>().Single().GetTotalDamage([me],b),56);
                    await Turn("FACET");Check("no facet growth",b.GetPowerAmount<StrengthPower>(),0);
                    if(light && !white){
                        Check("no healing after a mistake",b.CurrentHp,b.MaxHp/2);
                        Check("Vigor spent on big note",b.GetPowerAmount<VigorPower>(),0);
                    }
                    await Turn("DON");await Turn("RIM");await Turn("CUT");
                    Check("second chart",Body(b).Get("values").AsInt32Array()[0],white||light?5:4);
                    if(light && !white){
                        Check("second cut block",b.Block,100);
                        await Card<DefendPippi>();
                        Check("unfinished chart",b.Monster!.NextMove.Intents.OfType<AttackIntent>().Single().GetTotalDamage([me],b),68);
                    }
                    else await Card<StrikePippi>(b);
                    await Turn("FACET");break;
                case "gemclear":
                    b=await Enter<ChirouFight>(id);
                    await CreatureCmd.SetCurrentHp(b,b.MaxHp-40);
                    await Turn("DON");await Turn("RIM");await Turn("CUT");
                    await Card<StrikePippi>(b);await Card<DefendPippi>();
                    await Card<StrikePippi>(b);await Card<StrikePippi>(b);
                    await Card<DefendPippi>();
                    Check("perfect chart and extra play",b.Monster!.NextMove.Intents.OfType<AttackIntent>().Single().GetTotalDamage([me],b),48);
                    int hpBeforeNote=b.CurrentHp;
                    await Turn("FACET");
                    Check("perfect heals once",b.CurrentHp,hpBeforeNote+30);
                    break;
                case "rollnew":
                    b=await Enter<TaikoFinalFight>(id);
                    Yes("no drumroll on pair",!b.HasPower<TaikoRollPower>());
                    await Turn("PAIR");
                    int StrikesSoFar()=>CombatManager.Instance.History.Entries.OfType<DamageReceivedEntry>().Count(e=>e.Receiver==me && e.Dealer==b);
                    int prior=StrikesSoFar();
                    Check("five hits available",b.GetPower<TaikoRollPower>()!.DisplayAmount,5);
                    await CardCmd.AutoPlay(ctx,await AddHand<DefendPippi>(),null);
                    Check("autoplay ignored",StrikesSoFar(),prior);
                    for(int j=1;j<=2;j++){
                        await Card<DefendPippi>();
                        Check("one early hit per play",StrikesSoFar(),prior+j);
                        Check("remaining roll",b.GetPower<TaikoRollPower>()!.DisplayAmount,5-j);
                    }
                    await Turn("ROLL");
                    Check("only remaining hits on enemy turn",StrikesSoFar(),prior+5);
                    Yes("no drumroll on balloon",!b.HasPower<TaikoRollPower>());
                    await Turn("BALLOON");await Turn("CRUSH");await Turn("BASS");
                    await CreatureCmd.SetCurrentHp(b,b.MaxHp/3);
                    await Turn("PAIR");
                    Check("fast roll has seven hits",b.GetPower<TaikoRollPower>()!.DisplayAmount,7);
                    prior=StrikesSoFar();
                    for(int j=0;j<8;j++)await Card<DefendPippi>();
                    Check("quota cannot be exceeded",StrikesSoFar(),prior+7);
                    Yes("empty roll hidden",!b.HasPower<TaikoRollPower>());
                    await Turn("ROLL");
                    Check("no duplicate hits on empty roll",StrikesSoFar(),prior+7);
                    Yes("fast roll still inflates",b.HasPower<DrumBalloonPower>());
                    await Turn("CRUSH");break;
                case "taikonew":
                    b=await Enter<TaikoFinalFight>(id);
                    await Turn("PAIR");await CreatureCmd.SetCurrentHp(b,b.MaxHp*2/3);
                    await Turn("ROLL");await Turn("BALLOON");
                    Check("gear two balloon",Body(b).Get("values").AsInt32Array()[0],T(114,198)+balloonBonus);
                    await Turn("CRUSH");
                    await CreatureCmd.SetCurrentHp(b,b.MaxHp/3);
                    await Turn("PAIR");await Turn("ROLL");
                    int pop=Body(b).Get("values").AsInt32Array()[0];
                    Check("gear three balloon",pop,T(132,228)+balloonBonus);
                    await CreatureCmd.Damage(ctx,new[]{b},pop-1,ValueProp.Unpowered|ValueProp.Unblockable,me,null,null);
                    Yes("one point before pop",b.HasPower<DrumBalloonPower>());
                    await CreatureCmd.GainBlock(b,500,ValueProp.Unpowered,null,fast:true);
                    await Card<StrikePippi>(b);
                    Yes("balloon gone",!b.HasPower<DrumBalloonPower>());
                    Check("popped",Body(b).Get("values").AsInt32Array()[1],pop);
                    await Turn("CRUSH");Check("no recovery",b.Monster!.NextMove.Id=="PAIR_MOVE"?1:0,1);break;
                case "dom":
                    b=await Enter<NotePair>(id);
                    await Turn();
                    if(act==1)Check("gem block",b.Block,white?5:T(2,3));
                    else{
                        Check("opening ritual strength",b.GetPowerAmount<StrengthPower>(),1);
                        await Turn();
                        Check("motor strength",b.GetPowerAmount<StrengthPower>(),white||!light?3:2);
                    }
                    break;
                case "plate":
                    b=await Enter<HungryPlatterFight>(id);
                    await Turn("CATCH");await Turn("POUNCE");break;
                case "pair":
                    b=await Enter<NotePair>(id);Check("short hp",b.MaxHp,T(51,92));
                    var hold=Live()[1];
                    await Turn("DROP");
                    Check("held block",hold.Block,T(23,32)*(white?2:1));
                    await CreatureCmd.LoseBlock(ctx,hold,hold.Block,null);
                    await CreatureCmd.GainBlock(hold,3,ValueProp.Unpowered,null,fast:true);
                    Check("cannot reconnect",Body(hold).Get("values").AsInt32Array()[1],1);
                    await Turn("JACK");Check("released all block",hold.Block,0);await Turn();await Turn();break;
                case "swarm":
                    b=await Enter<NoteSwarm>(id);Check("swarm",Live().Length,3);
                    Yes("offset",Live()[2].Monster!.NextMove.Id=="TAIL_MOVE");
                    await Turn("HOLD");await Turn("LIFT");await Turn("TAIL");break;
                case "medley":
                    b=await Enter<ModeMedley>(id);Check("four modes",Live().Length,4);
                    Check("hp sum",Live().Sum(c=>c.MaxHp),T(212,390));
                    await Turn();await Turn();await Turn();await Turn();break;
                case "mage":
                    b=await Enter<OffsetFight>(id);
                    foreach(var move in new[]{"EARLY","LATER","LATE","EARLIER","EARLY","LATER"})await Turn(move);break;
                case "keys":
                    b=await Enter<FourKeys>(id);Check("four lanes",Live().Length,4);
                    for(int i=1;i<=6;i++){await Turn("ROW_"+i);if(i==2)await CreatureCmd.Kill(Live()[1]);}break;
                case "ryuta":
                    b=await Enter<OuendanFight>(id);
                    if(movie){await Force(b,"CLAP");await Turn("CLAP");await Turn("SHOUT");break;}
                    await Turn("STOMP");
                    for(int i=0;i<2;i++)await Card<StrikePippi>(b);
                    await Turn("CLAP");
                    for(int i=0;i<(white?2:1);i++)await Card<StrikePippi>(b);
                    await Turn("BOW");await Turn("RALLY");break;
                case "agent":
                    b=await Enter<AgentsFight>(id);
                    if(movie){await Force(b,"DANCE");await Turn("DANCE");break;}
                    await Turn("POINT");await Turn("DANCE");
                    for(int i=0;i<(white?4:3);i++)await Card<DefendPippi>();
                    Yes("on beat",b.Monster!.NextMove.Id=="FREEZE_MOVE");
                    await Card<StrikePippi>(b);Yes("off beat",b.Monster.NextMove.Id=="POSE_MOVE");
                    for(int i=1;i<(white?4:3);i++)await Card<DefendPippi>();
                    await Turn("FREEZE");await Turn("SPIN");break;
                case "chirou":case "perfect":
                    b=await Enter<ChirouFight>(id);
                    Check("Chirou hp",b.MaxHp,T(416,816));
                    if(movie)await Force(b,"RIM");else await Turn("DON");
                    await CreatureCmd.SetCurrentHp(b,b.MaxHp/2);
                    await Turn("RIM");await Turn("CUT");
                    var data=Body(b).Get("values").AsInt32Array();
                    Check("phase two gems",data[0],white?5:4);
                    if(id=="perfect"){
                        for(int i=0;i<data[0];i++)
                            if((data[3]&(1<<i))==0)await Card<StrikePippi>(b);else await Card<DefendPippi>();
                        await Turn("PERFECT");
                    }else{
                        if(!movie){await Card<StrikePippi>(b);await Card<StrikePippi>(b);Check("only one matched",Body(b).Get("values").AsInt32Array()[2],1);}
                        await Turn("SHOWER");
                    }
                    if(!movie)await Turn("FACET");break;
                case "taiko":case "pop":
                    b=await Enter<TaikoFinalFight>(id);Check("Taiko hp",b.MaxHp,T(704,1392));
                    await Turn("PAIR");
                    await CreatureCmd.SetCurrentHp(b,b.MaxHp/3);
                    await Turn("ROLL");
                    if(movie)break;
                    await Turn("BALLOON");
                    if(id=="pop"){
                        var goal=Body(b).Get("values").AsInt32Array()[0];
                        await CreatureCmd.GainBlock(b,180,ValueProp.Unpowered,null,fast:true);
                        for(int i=0;i<goal;i++)await Card<StrikePippi>(b);
                        await Turn("POP");
                    }else await Turn("CRUSH");
                    await Turn("BASS");break;
                default:continue;
            }
            if(flags.Contains("map") && dread && b.Monster is Chirou or Taikonator)Yes("dominion removed in boss room",run.Dominion==null);
            await Finish();
        }
        Yes("sound played",sounds>0);
    }
    private static void FinalePools()
    {
        foreach(var mode in new[]{GameMode.Standard,GameMode.Dread})
        foreach(var (pippi,custom) in new[]{(true,false),(false,false),(true,true)}){
            int b2=0,b3=0,normal=0,elite=0,errors=0;
            for(int i=0;i<48;i++){
                var p=pippi?Player.CreateForNewRun<PippiCharacter>(UnlockState.all,1):Player.CreateForNewRun<Ironclad>(UnlockState.all,1);
                var r=RunState.CreateForNewRun([p],[ModelDb.Act<Overgrowth>().ToMutable(),ModelDb.Act<Hive>().ToMutable(),ModelDb.Act<Glory>().ToMutable()],[],mode,custom,0,"SHOW"+i);
                foreach(var a in r.Acts){
                    a.GenerateRooms(r);
                    if(a.BossEncounter is ChirouFight)b2++;
                    if(a.BossEncounter is TaikoFinalFight)b3++;
                    var rooms=a.GetRoomsDebug();
                    normal+=rooms.normalEncounters.OfType<LateEncounter>().Count();
                    elite+=rooms.eliteEncounters.OfType<LateEncounter>().Count();
                    if(ActModel.FromSave(a.ToSave()).BossEncounter.Id!=a.BossEncounter.Id)errors++;
                }
            }
            bool allow=pippi&&!custom;
            foreach(int n in new[]{b2,b3,normal,elite})if((n>0)!=allow)errors++;
            ReportLine($"POOLS {mode} pippi={pippi} custom={custom} B2={b2} B3={b3} normal={normal} elite={elite}");
            Check("rooms and save",errors,0);
        }
    }
}
