using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Map;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Acts;
using MegaCrit.Sts2.Core.Models.Cards;
using MegaCrit.Sts2.Core.Models.Characters;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Nodes.Audio;
using MegaCrit.Sts2.Core.Nodes.Cards.Holders;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Nodes.Screens;
using MegaCrit.Sts2.Core.Nodes.Screens.Overlays;
using MegaCrit.Sts2.Core.Nodes.Screens.Map;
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
    // Pin the demo boss before the map and Dread dominion are constructed.
    // Separate seeded tests exercise the real unforced ActModel draw pools.
    private static void PinDemoBoss()
    {
        RunManager.Instance.DebugOnlyGetState()!.Acts[0].SetBossEncounter(ModelDb.Encounter<MainMenuEncounter>());
    }
    private static void MenuPools<T>(GameMode mode,bool pippi,bool custom) where T:ActModel
    {
        int seen=0,bad=0;
        for(int seed=0;seed<32;seed++)
        {
            var act=ModelDb.Act<T>().ToMutable();
            var p=pippi?Player.CreateForNewRun<PippiCharacter>(UnlockState.all,1):Player.CreateForNewRun<Ironclad>(UnlockState.all,1);
            var run=RunState.CreateForNewRun([p],[act,ModelDb.Act<Hive>().ToMutable(),ModelDb.Act<Glory>().ToMutable()],
                [],mode,custom,0,"MENUTEST"+seed);
            act.GenerateRooms(run);
            if(act.BossEncounter is MainMenuEncounter)seen++;
            if(ActModel.FromSave(act.ToSave()).BossEncounter.Id!=act.BossEncounter.Id)bad++;
        }
        string label=$"{typeof(T).Name} {mode} pippi={pippi} custom={custom}";
        Check(label+" boss appeared "+seen,(seen>0)?1:0,pippi&&!custom?1:0);
        Check(label+" room restore errors",bad,0);
    }

    private static async Task VerifyMenu(NGame game,bool light,string suite)
    {
        var tree=(SceneTree)Engine.GetMainLoop();
        bool movie=!string.IsNullOrWhiteSpace(Engine.GetWriteMoviePath());
        bool dread=suite.Contains("dread"),white=suite.Contains("white")||movie,fl=suite.Contains("mask");
        bool dt=suite.Contains("dt"),nc=suite.Contains("nc");
        if(movie)SaveManager.Instance.Progress.MarkFtueAsComplete("map_select_ftue");
        int asc=suite.Contains("asc")?9:0;
        new Harmony("pippi.test.menu.map").Patch(AccessTools.Method(typeof(RunManager),"GenerateRooms"),
            postfix:new HarmonyMethod(typeof(ReplayCheck),nameof(PinDemoBoss)));
        var player=Player.CreateForNewRun<PippiCharacter>(UnlockState.all,1);
        ActModel act=light?ModelDb.Act<Underdocks>():ModelDb.Act<Overgrowth>();
        var run=await game.StartNewSingleplayerRun(player,false,[act,ModelDb.Act<Hive>(),ModelDb.Act<Glory>()],[],
            "OSUMENU",dread?GameMode.Dread:GameMode.Standard,false,asc,null);
        SetChallenges(run,(white?64:0)|(dt?2:0)|(nc?4:0)|(fl?8:0));
        Check("map boss",run.Act.BossEncounter is MainMenuEncounter?1:0,1);
        var me=player.Creature;
        var ctx=new ThrowingPlayerChoiceContext();
        SaveManager.Instance.PrefsSave.FastMode=FastModeType.Normal;
        ModType("Settings.PippiAudioSettings").GetProperty("FastSolo")!.SetValue(null,!movie);
        Engine.TimeScale=movie?1:2.1;
        async Task Pause(double s)=>await tree.ToSignal(tree.CreateTimer(s),SceneTreeTimer.SignalName.Timeout);
        void Yes(string label,bool value)=>Check(label,value?1:0,1);
        int Tier(int a,int b)=>light?a:b;
        int bonus=asc>=9?1:0,play=Tier(7,9)+bonus,hits=white?3:2,edit=Tier(9,12)+bonus;
        int guard=Tier(9,12),gain=Tier(2,3)+(dread?1:0),vigor=white?Tier(2,3):0;
        bool Extra(int turn)=>nc?(white?turn%3!=0:turn%3==1):dt&&(white?turn%3!=1:turn%3==2);
        if(movie)
        {
            if(AudioServer.GetDriverName()!="Dummy")throw new InvalidOperationException("File output only");
            Engine.GetSingleton("FmodServer").Call("mute_all_events");
            tree.ProcessFrame+=()=>{
                if(AudioServer.GetDriverName()!="Dummy"||string.IsNullOrEmpty(Engine.GetWriteMoviePath()))return;
                if(AudioServer.IsBusMute(0))AudioServer.SetBusMute(0,false);
                if(AudioServer.GetBusVolumeDb(0)!=0)AudioServer.SetBusVolumeDb(0,0);
            };
            new Harmony("pippi.test.menu.movie").Patch(AccessTools.Method(typeof(NAudioManager),"PlayOneShot",
                [typeof(string),typeof(Dictionary<string,float>),typeof(float)]),
                prefix:new HarmonyMethod(typeof(ReplayCheck),nameof(NativeDrumSound)));
            loggingDrums=true;
        }
        if(!movie) {await CreatureCmd.SetMaxHp(me,400);await CreatureCmd.Heal(me,400);}
        var clips=new List<string>();
        var finished=new List<string>();
        int started=0;
        tree.NodeAdded+=child=>{
            if(child is not AudioStreamPlayer v||!v.HasMeta("menu_sound"))return;
            string key=v.GetMeta("menu_sound").AsString();
            MarkDrum($"CLIP {key} menu {v.PitchScale:F5} {v.VolumeDb:F2}");
            clips.Add(key);
            if(key=="welcome"||key=="seeya")
                v.Finished+=()=>{finished.Add(key);MarkDrum("FINISHED "+key);};
            Yes("SFX bus "+key,v.Bus.ToString()=="PippiBeatmapSfx");
            Callable.From(()=>{if(GodotObject.IsInstanceValid(v)&&v.Playing)started++;else ReportLine("MISSED "+key);}).CallDeferred();
        };
        var encounter=ModelDb.Encounter<MainMenuEncounter>();
        Yes("map ink and backing",encounter.MapNodeAssetPaths.All(path=>ResourceLoader.Exists(path)));
        ReportLine("BOSS "+encounter.Title.GetFormattedText());
        var map=NMapScreen.Instance!;
        if(movie&&!map.IsOpen)map.Open(isOpenedFromTopBar:true);
        await Pause(.45);
        var bossPoint=(NBossMapPoint)AccessTools.Field(typeof(NMapScreen),"_bossPointNode").GetValue(map)!;
        foreach(string suffix in new[]{"","_outline"})
        {
            var image=bossPoint.GetNode<TextureRect>(suffix==""?"%PlaceholderImage":"%PlaceholderOutline");
            ReportLine("MAP ART "+image.Texture.ResourcePath);
            Yes("map rendered "+suffix,encounter.MapNodeAssetPaths.Contains(image.Texture.ResourcePath));
        }
        if(movie)
        {
            // Let the native act banner clear before showing the map stamp.
            await Pause(4.0);
            AccessTools.Field(typeof(NMapScreen),"_targetDragPos").SetValue(map,new Vector2(0,1800));
            await Pause(.65);
            MarkDrum("MAP");
            await Pause(2.15);
            map.Close();
            await Pause(.40);
        }
        if(dread)
        {
            Yes("dominion model",run.Dominion is MainMenuDominion);
            ReportLine("DOMINION "+run.Dominion!.Description.GetFormattedText());
            await RunManager.Instance.EnterRoomDebug(RoomType.Monster,MapPointType.Monster,ModelDb.Encounter<ReturnSerpentWeak>().ToMutable(),false);
            await WaitFor(()=>player.PlayerCombatState?.Phase==PlayerTurnPhase.Play,"dominion room");
            var snake=me.CombatState!.Enemies.Single();
            int regen=white?18:light?8:15;
            Check("first-round regen",snake.GetPowerAmount<RegenPower>(),regen);
            CombatManager.Instance.SetReadyToEndTurn(player,canBackOut:false);
            await WaitFor(()=>player.PlayerCombatState?.TurnNumber==2&&player.PlayerCombatState.Phase==PlayerTurnPhase.Play,"dominion turn");
            Check("no second grant",snake.GetPowerAmount<RegenPower>(),regen-1);
            await CreatureCmd.Damage(ctx,new[]{snake},snake.CurrentHp,ValueProp.Unpowered|ValueProp.Unblockable,me,null,null);
            await Pause(1.3);
        }
        MarkDrum("ENTER");
        await RunManager.Instance.EnterRoomDebug(RoomType.Boss,MapPointType.Boss,encounter.ToMutable(),false);
        await WaitFor(()=>player.PlayerCombatState?.Phase==PlayerTurnPhase.Play,"menu boss");
        var combat=me.CombatState!;
        var enemy=combat.Enemies.Single();
        var model=(MainMenuBoss)enemy.Monster!;
        var node=enemy.GetCreatureNode()!;
        var body=node.Visuals.GetNode<Node2D>("%Visuals");
        var hand=NCombatRoom.Instance!.Ui.Hand;
        Yes("boss has no dominion",run.Dominion==null && ((CombatState)combat).Dominion==null);
        Check("boss hp",enemy.MaxHp,asc==9?Tier(254,330):Tier(235,306));
        Yes("rules power",enemy.HasPower<MenuSelectionPower>());
        var power=enemy.GetPower<MenuSelectionPower>()!;
        ReportLine("HOVER "+string.Join(" ",power.HoverTips.Select(t=>t.ToString())));
        Check("named moves",model.GenerateBestiaryMoveList(node.Visuals).Count,4);
        await Pause(movie?2.55:.7);
        MarkDrum("BEGIN");
        Check("welcome once",clips.Count(x=>x=="welcome"),1);

        IReadOnlyList<AbstractIntent> Intent()=>(IReadOnlyList<AbstractIntent>)AccessTools.Method(ModType("Difficulty.PippiTempoCombat"),"Preview")
            .Invoke(null,[model.NextMove,node])!;
        int[] Values(string move,int str,int vig)
        {
            if(move=="OPTIONS")return [];
            int first=move=="PLAY"?(play+str+vig)*hits:edit+str+vig;
            return Extra(combat.RoundNumber)?[first,edit+str]:[first];
        }
        void Expect(string shown,int str=0,int vig=0,bool aiming=false)
        {
            var intents=Intent();
            int[] actual=intents.OfType<AttackIntent>().Select(x=>x.GetTotalDamage([me],enemy)).ToArray();
            MarkDrum($"INTENT {model.NextMove.Id} shown={shown} aim={aiming} totals={string.Join('+',actual)}");
            Check("row",body.Get("row").AsInt32(),fl?-1:Array.IndexOf(new[]{"PLAY_MOVE","EDIT_MOVE","OPTIONS_MOVE"},model.NextMove.Id));
            Yes("aim state",body.Get("aiming").AsBool()==(aiming&&!fl));
            Check("visible intent count",node.IntentContainer.GetChildCount(),intents.Count);
            var shownIntents=node.IntentContainer.GetChildren().OfType<NIntent>()
                .Select(n=>(AbstractIntent)AccessTools.Field(typeof(NIntent),"_intent").GetValue(n)!).ToArray();
            Yes("live intent icons",shownIntents.Select(x=>x.GetType()).SequenceEqual(intents.Select(x=>x.GetType())));
            Yes("live damage",shownIntents.OfType<AttackIntent>().Select(x=>x.GetTotalDamage([me],enemy)).SequenceEqual(actual));
            if(fl){Yes("FL masks the forecast",intents.All(x=>x is UnknownIntent));return;}
            Check("highlighted button",body.Call("visible_row").AsInt32(),Array.IndexOf(new[]{"PLAY","EDIT","OPTIONS"},shown));
            Yes("projected totals",actual.SequenceEqual(Values(shown,str,vig)));
            Check("wound count in UI",intents.OfType<StatusIntent>().Sum(x=>x.CardCount),shown=="EDIT"?(white?2:1):0);
            Check("block icon",intents.OfType<DefendIntent>().Count(),shown=="OPTIONS"?1:0);
        }
        async Task<CardModel> Get<T>() where T:CardModel
        {
            var c=player.PlayerCombatState!.Hand.Cards.OfType<T>().FirstOrDefault();
            if(c==null)
            {
                c=combat.CreateCard<T>(player);
                await CardPileCmd.AddGeneratedCardToCombat(c,PileType.Hand,player);
                await Pause(.25);
            }
            return c;
        }
        async Task Play<T>(bool repeat=false) where T:CardModel
        {
            var c=await Get<T>();
            if(repeat)c.BaseReplayCount=1;
            MarkDrum("CARD "+typeof(T).Name);
            var action=new PlayCardAction(c,c.TargetType==TargetType.AnyEnemy?enemy:null);
            RunManager.Instance.ActionQueueSynchronizer.RequestEnqueue(action);
            await WaitFor(()=>action.State.ToString() is "Finished" or "Canceled","card "+typeof(T).Name);
            Yes("played "+typeof(T).Name,action.State.ToString()=="Finished");
            await Pause(movie?.93:.33);
        }
        // Drive the native target manager and its actual shared hover handlers
        // without moving the desktop mouse or changing the user's input mode.
        async Task Aim(string next,int str=0,int vig=0,bool commit=false)
        {
            var c=await Get<StrikePippi>();
            var holder=(NHandCardHolder)hand.GetCardHolder(c)!;
            var original=holder.Position;
            var scale=holder.Scale;
            var input=NControllerCardPlay.Create(holder);
            hand.AddChild(input);
            var manager=NTargetManager.Instance;
            var on=AccessTools.Method(typeof(NCardPlay),"OnCreatureHover").CreateDelegate<Action<MegaCrit.Sts2.Core.Nodes.Combat.NCreature>>(input);
            var off=AccessTools.Method(typeof(NCardPlay),"OnCreatureUnhover").CreateDelegate<Action<MegaCrit.Sts2.Core.Nodes.Combat.NCreature>>(input);
            var enter=Callable.From(on);var exit=Callable.From(off);
            manager.Connect(NTargetManager.SignalName.CreatureHovered,enter);
            manager.Connect(NTargetManager.SignalName.CreatureUnhovered,exit);
            var before=model.NextMove;
            void Disconnect()
            {
                if(manager.IsConnected(NTargetManager.SignalName.CreatureHovered,enter))manager.Disconnect(NTargetManager.SignalName.CreatureHovered,enter);
                if(manager.IsConnected(NTargetManager.SignalName.CreatureUnhovered,exit))manager.Disconnect(NTargetManager.SignalName.CreatureUnhovered,exit);
            }
            try
            {
                AccessTools.Method(typeof(NCardPlay),"CenterCard").Invoke(input,null);
                await Pause(movie?.26:.10);
                manager.StartTargeting(TargetType.AnyEnemy,holder.CardNode!,TargetMode.Controller,null,null);
                manager.OnNodeHovered(node);
                MarkDrum("AIM "+next);
                await Pause(movie?1.0:.31);
                Yes("hover cannot change move",ReferenceEquals(before,model.NextMove));
                Expect(next,str,vig,true);
                if(commit)
                {
                    MarkDrum("COMMIT");
                    AccessTools.Method(typeof(NTargetManager),"FinishTargeting").Invoke(manager,[false]);
                    Disconnect();
                    AccessTools.Method(typeof(NCardPlay),"TryPlayCard").Invoke(input,[enemy]);
                    await WaitFor(()=>!ReferenceEquals(before,model.NextMove),"manual switch");
                    await Pause(movie?1.62:.67);
                    return;
                }
                manager.OnNodeUnhovered(node);
                manager.CancelTargeting();
                MarkDrum("CANCEL");
                await Pause(movie?.64:.28);
                Yes("cancel retains actual move",ReferenceEquals(before,model.NextMove));
                Expect(before.Id.Replace("_MOVE",""),str,vig);
            }
            finally
            {
                if(manager.IsInSelection)manager.CancelTargeting();
                if(GodotObject.IsInstanceValid(input)){Disconnect();input.QueueFree();}
                if(GodotObject.IsInstanceValid(holder)&&!commit)
                {
                    holder.SetTargetPosition(original);
                    holder.SetTargetScale(scale);
                }
            }
        }
        int Wounds()=>new[]{PileType.Hand,PileType.Draw,PileType.Discard,PileType.Exhaust}
            .Sum(p=>p.GetPile(player).Cards.Count(c=>c is Wound));
        async Task Turn(string move,int str=0,int vig=0)
        {
            Yes("actual move "+move,model.NextMove.Id==move+"_MOVE");
            Expect(move,str,vig);
            int round=combat.RoundNumber,hp=me.CurrentHp,block=me.Block,wounds=Wounds(),extra=clips.Count(k=>k=="tap");
            int total=Values(move,str,vig).Sum();
            MarkDrum("TURN "+round+" "+move);
            CombatManager.Instance.SetReadyToEndTurn(player,canBackOut:false);
            await WaitFor(()=>combat.RoundNumber>round&&player.PlayerCombatState?.Phase==PlayerTurnPhase.Play,"next turn "+round);
            await Pause(movie?1.32:.42);
            MarkDrum($"RESOLVED {round} hp={me.CurrentHp} wounds={Wounds()}");
            Check("damage",hp-me.CurrentHp,Math.Max(0,total-block));
            Check("wounds",Wounds()-wounds,move=="EDIT"?(white?2:1):0);
            if(move=="EDIT"&&white)Yes("top wound drawn",player.PlayerCombatState!.Hand.Cards.Any(c=>c is Wound));
            Check("click count",clips.Count(k=>k=="tap")-extra,move!="OPTIONS"&&Extra(round)?1:0);
            Check("strength",enemy.GetPowerAmount<StrengthPower>(),str+(move=="OPTIONS"?gain:0));
            Check("vigor",enemy.GetPowerAmount<VigorPower>(),move=="OPTIONS"?vigor:0);
            if(move=="OPTIONS")Check("block",enemy.Block,guard);
            Yes("next round switch available",body.Get("available").AsBool()==!fl);
        }
        if(dread)
        {
            Expect("EDIT");
            await Turn("EDIT");
            await Turn("OPTIONS");
            await Turn("PLAY",gain,vigor);
        }
        else
        {
            Expect("PLAY");
            if(!movie)
            {
                await PlayerCmd.GainEnergy(12,player);
                await Play<RepeatSlider>();
                var finger=await Get<FingerSwitch>();
                var others=player.PlayerCombatState!.Hand.Cards.Where(x=>x!=finger).ToArray();
                if(others.Length>0)await CardPileCmd.Add(others,PileType.Discard);
                await Play<FingerSwitch>();
                var auto=combat.CreateCard<StrikePippi>(player);
                await CardPileCmd.AddGeneratedCardToCombat(auto,PileType.Draw,player);
                await CardCmd.AutoPlay(ctx,auto,enemy);
                Yes("area, random and autoplay leave menu alone",model.NextMove.Id=="PLAY_MOVE");
                await CreatureCmd.GainBlock(enemy,60,ValueProp.Move,null,fast:true);
            }
            await Aim("EDIT");
            int before=enemy.CurrentHp;
            await Aim("EDIT",commit:true);
            if(!movie)
            {
                Check("blocked hit still moved menu",enemy.CurrentHp,before);
                await Play<Pippi.PippiCode.Cards.Stream>(true);
                Yes("replay and subsequent strikes cannot move twice",model.NextMove.Id=="EDIT_MOVE");
            }
            Yes("cursor spent",!body.Get("available").AsBool());
            await Turn("EDIT");
            await Aim("PLAY");
            if(movie)await Play<DefendPippi>();
            await Turn("OPTIONS");
            await Aim("EDIT",gain,vigor);
            await Turn("PLAY",gain,vigor);
            if(!movie)
            {
                await Aim("OPTIONS",gain,0,true);
                await Turn("OPTIONS",gain);
                await Aim("EDIT",2*gain,vigor,true);
                await Turn("EDIT",2*gain,vigor);
                await Aim("PLAY",2*gain,0,true);
                await Turn("PLAY",2*gain);
            }
        }
        if(movie)await Pause(.38);
        MarkDrum("LAST_CARD");
        if(suite.Contains("instant"))SaveManager.Instance.PrefsSave.FastMode=FastModeType.Instant;
        // Set the demonstration boss within lethal range, then let an actual
        // card kill it. Native death, rewards and transitions are untouched.
        await CreatureCmd.SetCurrentHp(enemy,1);
        await Pause(movie?.60:.15);
        await Play<StrikePippi>();
        await WaitFor(()=>!CombatManager.Instance.IsInProgress,"victory");
        await Pause(movie?4.1:2.3);
        await WaitFor(()=>NOverlayStack.Instance?.Peek() is NRewardsScreen,"native boss rewards");
        Yes("native boss rewards open",NOverlayStack.Instance?.Peek() is NRewardsScreen);
        Yes("player survived",me.IsAlive);
        Check("goodbye once",clips.Count(k=>k=="seeya"),1);
        await WaitFor(()=>finished.Contains("seeya"),"complete voice playback");
        Yes("both phrases finished once",finished.SequenceEqual(new[]{"welcome","seeya"}));
        Check("all sounds started",started,clips.Count);
        MarkDrum("END");
        if(!movie)
        {
            MenuPools<Overgrowth>(GameMode.Standard,true,false);
            MenuPools<Underdocks>(GameMode.Dread,true,false);
            MenuPools<Overgrowth>(GameMode.Standard,false,false);
            MenuPools<Underdocks>(GameMode.Standard,true,true);
            Check("absent later",ModelDb.Act<Hive>().AllBossEncounters.Concat(ModelDb.Act<Glory>().AllBossEncounters).OfType<MainMenuEncounter>().Count(),0);
        }
    }
}
