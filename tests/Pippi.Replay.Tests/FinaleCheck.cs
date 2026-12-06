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
        if(flags.Contains("map"))new Harmony("pippi.check.festival.map").Patch(AccessTools.Method(typeof(RunManager),"GenerateRooms"),postfix:new HarmonyMethod(typeof(ReplayCheck),nameof(PinFestivalBosses)));
        var player=Player.CreateForNewRun<PippiCharacter>(UnlockState.all,1);
        var run=await game.StartNewSingleplayerRun(player,false,
            [ModelDb.Act<Overgrowth>(),ModelDb.Act<Hive>(),ModelDb.Act<Glory>()],[],"FESTIVAL",dread?GameMode.Dread:GameMode.Standard,false,flags.Contains("high")?10:0,null);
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
        foreach(string id in suite.Split('-')){
            Creature b;
            switch(id){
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
                    Check("fire through block",fire,white?T(3,4):dt||flags.Contains("nc")?3:2);
                    if(id=="cursornew"){
                        if(me.Block>0)await CreatureCmd.LoseBlock(ctx,me,me.Block,null);
                        await Turn("FINALE");
                        Check("strength on leak",b.GetPowerAmount<StrengthPower>(),T(3,5));
                        fire=Body(b).Get("progress").AsInt32();
                    }
                    await CreatureCmd.GainBlock(me,900,ValueProp.Unpowered,null,fast:true);
                    await Turn("FINALE",true);
                    Check("strength on MISS",b.GetPowerAmount<StrengthPower>(),(id=="cursornew"?T(3,5):0)-fire);
                    await Turn("POINT");break;
                case "denied":
                    b=await Enter<HungryPlatterFight>(id);
                    await CreatureCmd.Kill(Live()[1]);await Turn("CATCH");await Turn("POUNCE");await Turn("TOSS");
                    Check("fresh cherry",Live().Length,2);
                    await Turn("CATCH");await Turn("POUNCE");break;
                case "solokey":
                    b=await Enter<FourKeys>(id);await Turn("ROW_1");
                    foreach(var c in Live().Where(c=>c.Monster is not GuardF).ToArray())await CreatureCmd.Kill(c);
                    await Turn("ROW_2");await Turn("SOLO_LIFT");await Turn("SOLO_TAP");await Turn("SOLO_JACK");break;
                case "bownew":
                    b=await Enter<OuendanFight>(id);await Turn("STOMP");await Turn("CLAP");
                    await Turn("SHOUT");await Turn("STOMP");await Turn("CLAP");
                    await CreatureCmd.SetCurrentHp(b,b.MaxHp/2);
                    await Turn("BOW");await Turn("THREE");await Turn("THREE_MORE");await Turn("SEVEN");await Turn("LAST");
                    Check("kept previous strength",b.GetPowerAmount<StrengthPower>(),2*T(2,3));break;
                case "agentnew":
                    b=await Enter<AgentsFight>(id);await Turn("POINT");await Turn("DANCE");
                    for(int i=0;i<(white?4:3);i++)await Card<DefendPippi>();
                    Check("pose lit",Body(b).Get("values").AsInt32Array()[1],white?4:3);
                    await Turn("POSE");Check("pose gained strength",b.GetPowerAmount<StrengthPower>(),T(3,4));
                    await Turn("POINT");await Turn("DANCE");await Turn("POSE");break;
                case "gemnew":
                    b=await Enter<ChirouFight>(id);await Turn("DON");await Turn("RIM");await Turn("CUT");
                    var gems=Body(b).Get("values").AsInt32Array();
                    await CreatureCmd.SetCurrentHp(b,b.MaxHp/2);
                    Check("locked gems",Body(b).Get("values").AsInt32Array()[0],white?4:3);
                    for(int i=0;i<gems[0];i++)
                        if((gems[3]&(1<<i))==0)await Card<StrikePippi>(b);else await Card<DefendPippi>();
                    await Turn("FACET");Check("perfect gain",b.GetPowerAmount<StrengthPower>(),T(3,5)+(dread?1:0));
                    await Turn("DON");await Turn("RIM");await Turn("CUT");
                    Check("second chart",Body(b).Get("values").AsInt32Array()[0],white?5:4);
                    await Card<StrikePippi>(b);await Turn("FACET");break;
                case "taikonew":
                    b=await Enter<TaikoFinalFight>(id);
                    await Turn("PAIR");await CreatureCmd.SetCurrentHp(b,b.MaxHp*2/3);
                    await Turn("ROLL");await Turn("BALLOON");await Turn("CRUSH");await Turn("BASS");
                    await CreatureCmd.SetCurrentHp(b,b.MaxHp/3);
                    await Turn("PAIR");await Turn("ROLL");
                    int pop=Body(b).Get("values").AsInt32Array()[0];
                    Check("gear three balloon",pop,6+(white?1:0)+(dread?1:0));
                    await CreatureCmd.GainBlock(b,500,ValueProp.Unpowered,null,fast:true);
                    for(int i=0;i<pop;i++)await Card<StrikePippi>(b);
                    Check("popped",Body(b).Get("values").AsInt32Array()[1],pop);
                    await Turn("CRUSH");await Turn("BASS");break;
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
                    await Turn();await Turn();await Turn();break;
                case "mage":
                    b=await Enter<OffsetFight>(id);
                    foreach(var move in new[]{"EARLY","LATER","LATE","LATE_AGAIN","EARLIER","EARLY_AGAIN"})await Turn(move);break;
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
