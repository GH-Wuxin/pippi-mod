using Godot;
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
    private static async Task VerifyHiveElites(NGame game,bool light,string suite)
    {
        var tree=(SceneTree)Engine.GetMainLoop();
        var manager=RunManager.Instance;
        bool movie=!string.IsNullOrWhiteSpace(Engine.GetWriteMoviePath());
        // A fresh test profile otherwise opens a modal over the next debug room.
        SaveManager.Instance.Progress.MarkFtueAsComplete("obtain_relic_ftue");
        var flags=suite.Split('-').ToHashSet();
        bool white=flags.Contains("white"),dt=flags.Contains("dt"),nc=flags.Contains("nc"),hr=flags.Contains("hr"),fl=flags.Contains("mask");
        int asc=flags.Contains("asc")?9:0;
        int Tier(int a,int b)=>light?a:b;
        int Hp(int a,int b)=>(int)Math.Round(Tier(a,b)*(asc>0?1.08m:1m))*(hr?7:1);
        void Yes(string s,bool ok)=>Check(s,ok?1:0,1);
        var player=Player.CreateForNewRun<PippiCharacter>(UnlockState.all,1);
        var run=await game.StartNewSingleplayerRun(player,false,
            [ModelDb.Act<Overgrowth>(),ModelDb.Act<Hive>(),ModelDb.Act<Glory>()],[],"GHOSTREPLAY",hr?GameMode.Dread:GameMode.Standard,false,asc,null);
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
            new Harmony("pippi.test.elite.movie").Patch(AccessTools.Method(typeof(NAudioManager),"PlayOneShot",
                [typeof(string),typeof(Dictionary<string,float>),typeof(float)]),
                prefix:new HarmonyMethod(typeof(ReplayCheck),nameof(NativeDrumSound)));
            loggingDrums=true;
        }
        int clips=0,streamNotes=0;
        tree.NodeAdded+=child=>{
            if(child is not AudioStreamPlayer v || v.Stream==null)return;
            var path=v.Stream.ResourcePath;
            if(!path.Contains("/monsters/hive_elites/"))return;
            if(path.EndsWith("/stream.wav"))streamNotes++;
            MarkDrum($"CLIP {Path.GetFileNameWithoutExtension(path)} {path.Split('/')[^2]} {v.PitchScale:F5} {v.VolumeDb:F2}");
            clips++;
            Yes("sound bus",v.Bus.ToString()=="PippiBeatmapSfx");
        };
        if(flags.Contains("pools"))Elite2Pools();
        await CreatureCmd.SetMaxHp(me, movie ? 500 : 2100);
        Node2D Body(Creature c) => c.GetCreatureNode()!.Visuals.GetNode<Node2D>("%Visuals");
        Creature[] Live() => me.CombatState!.Enemies.Where(c => c.IsAlive).ToArray();
        int Draws() => CombatManager.Instance.History.Entries.OfType<CardDrawnEntry>().Count();
        int tipDamage = 0;
        string key = "";
        int breaks = 0;
        tree.NodeAdded += n => {
            if(n is AudioStreamPlayer a && a.Stream?.ResourcePath.EndsWith("/hive_elites/break.wav")==true) breaks++;
        };
        async Task<Creature> Enter(string id)
        {
            key=id;
            await CreatureCmd.Heal(me,me.MaxHp);
            bool ghost=id.StartsWith("cursor");
            EncounterModel enc=ghost?ModelDb.Encounter<GhostCursorFight>():ModelDb.Encounter<HungryPlatterFight>();
            MarkDrum("ENTER "+id);
            await manager.EnterRoomDebug(RoomType.Elite,MapPointType.Elite,enc.ToMutable(),false);
            await WaitFor(()=>player.PlayerCombatState?.Phase==PlayerTurnPhase.Play,"enter "+id);
            Check("elite size",Live().Length,ghost?1:2);
            var boss=Live()[0];
            Check("base hp",boss.MaxHp,ghost?Hp(184,325):Hp(159,292));
            foreach(var c in Live())
            {
                ReportLine("MONSTER "+c.Monster!.Title.GetFormattedText());
                Yes("bestiary",c.Monster.GenerateBestiaryMoveList(c.GetCreatureNode()!.Visuals).Count>0);
                foreach(var p in c.Powers.OfType<HiveElitePower>())
                    foreach(var h in p.HoverTips) {
                        var text=h.ToString()!;
                        ReportLine("TIP "+text);
                        Yes("localized",!text.Contains("MISSING")&&!text.Contains("{Hits}")&&!text.Contains("{Step}"));
                    }
            }
            if(!ghost)CheckCherry(boss);
            await Pause(movie?1.55:.30);
            MarkDrum("BEGIN "+key);
            await Pause(movie?.64:.08);
            return boss;
        }
        void CheckCherry(Creature boss)
        {
            var c=Live().Single(x=>x.Monster is HangingCherry);
            Check("cherry hp",c.MaxHp,Hp(34,55));
            Check("one native minion power",c.GetPowerInstances<MinionPower>().Count(),1);
            Yes("cherry is secondary and platter is primary",c.IsSecondaryEnemy&&boss.IsPrimaryEnemy);
            Yes("cherry keeps pick power",c.HasPower<PickCherryPower>());
            var diff=c.GetCreatureNode()!.Position-boss.GetCreatureNode()!.Position;
            Yes("fruit above and separate "+diff,Math.Abs(diff.X-122)<1&&Math.Abs(diff.Y+314)<1);
            Yes("targetable fruit",c.IsAlive&&c.Monster!.NextMove.Id=="FALL_MOVE");
            var name=c.Monster!.NextMove.Intents[0].GetHoverTip([me],c).ToString()!;
            ReportLine("FALL "+name);
            Yes("fall tooltip",name.Contains("下落")||name.Contains("Falling"));
        }
        async Task Turn(Creature boss,string move,int mainHits,int expectedProgress=-1,bool guard=false,bool poison=false)
        {
            var monster=boss.Monster!;
            int round=me.CombatState!.RoundNumber;
            bool extra=move!="TOSS"&&(nc?(white?round%3!=0:round%3==1):dt&&(white?round%3!=1:round%3==2));
            Yes("move "+monster.NextMove.Id,monster.NextMove.Id==move+"_MOVE");
            await Pause(movie?.32:.18);
            var actual=boss.GetCreatureNode()!.IntentContainer.GetChildren().OfType<NIntent>()
                .Select(n=>(AbstractIntent)AccessTools.Field(typeof(NIntent),"_intent").GetValue(n)!).ToArray();
            var attacks=actual.OfType<AttackIntent>().ToArray();
            if(fl)Yes("masked",actual.Length>0&&actual.All(i=>i is UnknownIntent));
            else {
                Check("shown attacks "+move,attacks.Length,(mainHits>0?1:0)+(extra?1:0));
                if(mainHits>0)Check("shown repeats",attacks[0].Repeats,mainHits);
                if(extra)Check("single bonus",attacks[^1].Repeats,1);
                if(move=="CATCH"&&!poison)Check("conditional buff",actual.OfType<BuffIntent>().Count(),Live().Length==2?1:0);
            }
            int[] values=attacks.Select(a=>a.GetTotalDamage([me],boss)).ToArray();
            tipDamage=values.Sum();
            if(guard){
                if(movie)await Play<DefendPippi>();
                int need=fl?220:values[0]+(me.GetPower<InsatiableDominionPower>()?.DisplayAmount??0);
                if(me.Block<need)await CreatureCmd.GainBlock(me,need-me.Block,ValueProp.Unpowered,null,fast:true);
                MarkDrum("GUARD "+key+" "+me.Block);
                await Pause(movie?.64:.13);
            }
            MarkDrum($"INTENT {key} {round} {move} totals={string.Join('+',values)} hits={string.Join('+',attacks.Select(a=>a.Repeats))}");
            var history=CombatManager.Instance.History;
            int start=history.Entries.Count();
            MarkDrum("TURN "+key+" "+round);
            var frames=new List<long>();
            DamageReceivedEntry? last=null;
            void OnHit()
            {
                if(history.Entries.LastOrDefault() is not DamageReceivedEntry e || ReferenceEquals(e,last)
                    || e.Receiver!=me || e.Dealer!=boss)return;
                last=e;
                frames.Add((long)Engine.GetProcessFrames());
                MarkDrum($"DAMAGE {key} {round} {move} {frames.Count} total={e.Result.TotalDamage} hpLoss={e.Result.UnblockedDamage}");
            }
            history.Changed+=OnHit;
            try
            {
                CombatManager.Instance.SetReadyToEndTurn(player,canBackOut:false);
                await WaitFor(()=>player.PlayerCombatState?.TurnNumber>round&&player.PlayerCombatState.Phase==PlayerTurnPhase.Play,"next "+key+" "+round);
            }
            finally { history.Changed-=OnHit; }
            await Pause(movie?.65:.23);
            var results=history.Entries.Skip(start).OfType<DamageReceivedEntry>().Where(e=>e.Receiver==me&&e.Dealer==boss).ToArray();
            int dealt=results.Sum(e=>e.Result.TotalDamage);
            if(!fl&&!poison)Check("actual attack vs visible intent",dealt,tipDamage);
            Check("actual hits",results.Length,mainHits+(extra?1:0));
            Check("observed hits",frames.Count,results.Length);
            if(movie && monster is GhostCursor && move is "STREAM" or "FINALE" && frames.Count>=mainHits)
            {
                int gap=move=="STREAM"?5:4;
                for(int i=1;i<mainHits;i++)
                    Yes("normal speed burst spacing",Math.Abs(frames[i]-frames[0]-i*gap)<=1);
            }
            if(expectedProgress>=0)Check("visual progress",Body(boss).Get("progress").AsInt32(),expectedProgress);
            if(guard&&!fl&&extra&&values[1]>0)Yes("bonus hurt after guarded main",results.Last().Result.UnblockedDamage>0);
            MarkDrum($"RESOLVED {key} {round} hp={me.CurrentHp} attack={dealt} progress={Body(boss).Get("progress").AsInt32()}");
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
            await Pause(movie?.88:.45);
        }
        async Task Kill(Creature c){await Lethal(c);await Play<StrikePippi>(c);}
        async Task Pick(Creature boss)
        {
            int before=Draws();
            await Kill(Live().Single(c=>c.Monster is HangingCherry));
            Check("one immediate draw",Draws()-before,1);
            Check("empty",Live().Length,1);
            Check("empty visual",Body(boss).Get("progress").AsInt32(),0);
        }
        foreach(string id in suite.Split('-'))
        {
            if(id is not ("plate" or "pick" or "poison" or "skip" or "both" or "cursor" or "cursorstop" or "cursorthorns"))continue;
            var boss=await Enter(id);
            int gain=white?Tier(7,10):Tier(4,6);
            int step=white?2:1,cap=Tier(3,4),chain=Math.Min(cap,step*2);
            int beforeBreak=breaks;
            switch(id){
                case "plate":
                    int hand=Draws();
                    await Turn(boss,"CATCH",1,2);
                    // Normal Pippi gains one chapter draw in the Hive. Only the
                    // normal deal is allowed after the fruit leaves by Escape.
                    Check("normal hand after eating",Draws()-hand,Tier(5,6));
                    Check("no extra draw outside the deal",CombatManager.Instance.History.Entries
                        .OfType<CardDrawnEntry>().Skip(hand).Count(e=>!e.FromHandDraw),0);
                    Check("eaten fruit gone",Live().Length,1);
                    if(!hr)Check("meal strength",boss.GetPowerAmount<StrengthPower>(),gain);
                    await Turn(boss,"POUNCE",white?4:3,2);
                    await Turn(boss,"TOSS",0,1);
                    CheckCherry(boss);
                    Check("toss block",boss.Block,Tier(15,21));
                    await Pick(boss);
                    await Turn(boss,"CATCH",1,0);
                    if(!hr)Check("only one meal",boss.GetPowerAmount<StrengthPower>(),gain+Tier(2,3));
                    await Turn(boss,"POUNCE",2,0);
                    break;
                case "pick":
                    await Pick(boss);
                    await Turn(boss,"CATCH",1,0);
                    await Turn(boss,"POUNCE",2,0);
                    await Turn(boss,"TOSS",0,1);
                    CheckCherry(boss);break;
                case "poison":
                    var cherry=Live()[1];
                    await Lethal(cherry);
                    await PowerCmd.Apply<PoisonPower>(ctx,cherry,2,me,null);
                    int draws=Draws();
                    await Turn(boss,"CATCH",1,0,poison:true);
                    Check("next hand plus one",Draws()-draws,Tier(6,7));
                    var drawn=CombatManager.Instance.History.Entries.OfType<CardDrawnEntry>().Skip(draws).ToArray();
                    Yes("bonus follows normal draw",drawn.Length>1&&!drawn[^1].FromHandDraw&&drawn[..^1].All(d=>d.FromHandDraw));
                    draws=Draws();
                    await Turn(boss,"POUNCE",2,0);
                    Check("extra draw expires",Draws()-draws,Tier(5,6));
                    break;
                case "both":
                    foreach(var c in Live())await Lethal(c);
                    await Play<RepeatSlider>();break;
                case "skip":
                    // History is cleared on victory. Observe additions before teardown.
                    var leftover=Live().Single(c=>c.Monster is HangingCherry);
                    var history=CombatManager.Instance.History;
                    int oldDraw=Draws(),maxDraw=oldDraw;
                    void Track()=>maxDraw=Math.Max(maxDraw,Draws());
                    history.Changed+=Track;
                    try{await Kill(boss);}finally{history.Changed-=Track;}
                    Yes("native minion cleanup kills the cherry",leftover.IsDead);
                    Check("dismissed cherry does not draw",maxDraw-oldDraw,0);
                    if(flags.Contains("reward")){
                        await WaitFor(()=>NOverlayStack.Instance?.Peek() is NRewardsScreen,"native elite rewards");
                        Yes("elite rewards open",NOverlayStack.Instance?.Peek() is NRewardsScreen);
                    }
                    break;
                case "cursor":
                    await Turn(boss,"POINT",1,step);
                    if(flags.Contains("partial")){
                        int damage=(Tier(8,11)+(asc>=9?1:0))*(white?4:3);
                        await CreatureCmd.GainBlock(me,damage-1,ValueProp.Unpowered,null,fast:true);
                    }
                    await Turn(boss,"STREAM",white?4:3,chain);
                    await Turn(boss,"FINALE",2+chain,Math.Min(cap,3*step));
                    await Turn(boss,"POINT",1,Math.Min(cap,4*step));
                    await Turn(boss,"STREAM",white?4:3,0,guard:true);
                    Check("one break",breaks-beforeBreak,1);
                    await Turn(boss,"FINALE",2,step);
                    if(!hr)Check("both finales grant strength",boss.GetPowerAmount<StrengthPower>(),2*Tier(3,5));
                    break;
                case "cursorthorns":
                {
                    await Turn(boss,"POINT",1,step);
                    await Lethal(boss,3);
                    await PowerCmd.Apply<ThornsPower>(ctx,me,2,me,null);
                    // Combat history can be cleared on victory. Observe each HP
                    // transition at the creature and count actual note cues too.
                    int before=streamNotes,incoming=0,reflected=0;
                    void Lost(int from,int to){if(to<from){incoming++;MarkDrum($"PLAYER_HP {from} {to}");}}
                    void Returned(int from,int to){if(to<from){reflected++;MarkDrum($"CURSOR_HP {from} {to}");}}
                    me.CurrentHpChanged+=Lost;
                    boss.CurrentHpChanged+=Returned;
                    try
                    {
                        CombatManager.Instance.SetReadyToEndTurn(player,canBackOut:false);
                        await WaitFor(()=>!CombatManager.Instance.IsInProgress,"retaliation ends run");
                        await Pause(.45);
                    }
                    finally { me.CurrentHpChanged-=Lost;boss.CurrentHpChanged-=Returned; }
                    Check("stopped after two notes",incoming,2);
                    Check("each note reflected",reflected,2);
                    Check("no sound after death",streamNotes-before,2);
                    Check("retaliation lethal",boss.CurrentHp,0);
                    break;
                }
                case "cursorstop":
                    await Turn(boss,"POINT",1,step);
                    await Turn(boss,"STREAM",white?4:3,0,guard:true);
                    await Turn(boss,"FINALE",2,0,guard:true);
                    Check("no repeat break at zero",breaks-beforeBreak,1);break;
            }
            MarkDrum("FINISH "+key);
            if(boss.IsAlive)await Kill(boss);
            await WaitFor(()=>!CombatManager.Instance.IsInProgress,"win "+key);
            await Pause(movie?1.05:.36);
            MarkDrum("END "+key);
            await Pause(.22);
        }
        Yes("actor voices",clips>0);
        ReportLine("CUES "+clips);
    }

    private static void Elite2Pools()
    {
        foreach(var (mode,pippi,custom) in new[]{(GameMode.Standard,true,false),(GameMode.Dread,true,false),
            (GameMode.Standard,false,false),(GameMode.Standard,true,true)})
        {
            int bad=0;
            for(int i=0;i<32;i++){
                var player=pippi?Player.CreateForNewRun<PippiCharacter>(UnlockState.all,1):Player.CreateForNewRun<Ironclad>(UnlockState.all,1);
                var act=ModelDb.Act<Hive>().ToMutable();
                var run=RunState.CreateForNewRun([player],[ModelDb.Act<Overgrowth>().ToMutable(),act,ModelDb.Act<Glory>().ToMutable()],[],mode,custom,0,"E2POOL"+i);
                act.GenerateRooms(run);
                var rooms=act.GetRoomsDebug();
                var elite=rooms.eliteEncounters;
                if(elite.OfType<HiveEliteEncounter>().Select(e=>e.Id).Distinct().Count()!=(pippi&&!custom?2:0))bad++;
                if(rooms.normalEncounters.OfType<HiveEliteEncounter>().Any())bad++;
                if(!elite.Select(e=>e.Id).SequenceEqual(ActModel.FromSave(act.ToSave()).GetRoomsDebug().eliteEncounters.Select(e=>e.Id)))bad++;
                if(run.Acts.Where(a=>a!=act).SelectMany(a=>a.AllEliteEncounters).OfType<HiveEliteEncounter>().Any())bad++;
            }
            Check($"pools and save {mode} pippi={pippi} custom={custom}",bad,0);
        }
    }
}
