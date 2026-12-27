using MegaCrit.Sts2.Core.Context;
using BaseLib.Abstracts;
using BaseLib.Patches.Content;
using Godot;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Encounters;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Acts;
using MegaCrit.Sts2.Core.Models.Dread;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.ValueProps;
using Pippi.PippiCode.Difficulty;
using Pippi.PippiCode.Powers;

namespace Pippi.PippiCode.Monsters;

// All counters are combat state. Only the choice of which player's stars and
// follow-up damage to display depends on the local peer.
public sealed class Ippongi : LateActor
{
    protected override string Art=>"ryuta";
    public override float DeathAnimLengthOverride => 4.36f;
    public override int MinInitialHp=>Rules.Hp(276,539);
    protected override Task Rule()=>Apply<RallyBeatPower>();
    private bool bowed,interrupting;
    private int Gain=>T(2,3);
    internal override bool SkipBonus=>interrupting;
    internal override int GainBeforeBonus(string id)=>id is "SHOUT_MOVE" or "LAST_MOVE"?Gain:0;
    protected override int[] Display=>NextMove.Id switch {
        "THREE_MOVE"=>[3,0,1], "THREE_MORE_MOVE"=>[3,0,2], "SEVEN_MOVE"=>[7,0,3],
        "LAST_MOVE"=>[0,0,4], "BOW_MOVE"=>[0,0,1], _=>[0,0,0] };

    public override async Task AfterCurrentHpChanged(Creature c,decimal delta)
    {
        if(c!=Creature || !c.IsAlive || c.CombatState==null || bowed || Phase==0 || MoveStateMachine==null)return;
        bowed=true;
        if(Creature.GetPower<RallyBeatPower>() is {} call)await PowerCmd.Remove(call);
        interrupting=IsPerformingMove;
        if(NextMove.Id=="STUNNED")
        {
            NextMove.FollowUpState=Move("THREE_MOVE");
            if(!IsPerformingMove)await Gesture("bow",[],()=>Task.CompletedTask);
        }
        else Switch("BOW");
        await Changed("clear");
    }

    internal override void OnPlan(string previous)
    {
        interrupting=false;
        if(!bowed && Phase!=0 && Creature.IsAlive){bowed=true;Switch("BOW");}
    }

    private sealed class Crescendo:SingleAttackIntent
    {
        private readonly int first;
        public Crescendo(int start):base(start)=>first=start;
        public override int Repeats=>7;
        private int[] Hits(IEnumerable<Creature> targets,Creature owner)=>Enumerable.Range(first,7)
            .Select(n=>new SingleAttackIntent(n).GetSingleDamage(targets,owner)).ToArray();
        public override int GetTotalDamage(IEnumerable<Creature> targets,Creature owner)=>Hits(targets,owner).Sum();
        public override LocString GetIntentLabel(IEnumerable<Creature> targets,Creature owner)
        {
            var text=new LocString("intents","PIPPI-CRESCENDO.label");
            text.Add("Total",GetTotalDamage(targets,owner));return text;
        }
        protected override LocString GetIntentDescription(IEnumerable<Creature> targets,Creature owner)
        {
            var text=new LocString("intents","PIPPI-CRESCENDO.description");
            text.Add("Hits",string.Join(" → ",Hits(targets,owner)));return text;
        }
    }
    private MoveState Shout(string id,int damage)=>new(id,async t=>{
        await Attack(t,"shout",damage);
        if(Creature.IsAlive)await Strength(Creature,Gain);
    },One(damage),new BuffIntent());

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var stomp=Hit("STOMP","stomp",H(23,33));
        var clap=Series("CLAP","cheer",H(10,15),()=>W?4:3);
        var shout=Shout("SHOUT_MOVE",H(48,70));
        var bow=Rest("BOW","bow");
        bow.MustPerformOnceBeforeTransitioning=true;
        var first=Series("THREE","cheer",H(10,14),()=>3);
        var second=new MoveState("THREE_MORE_MOVE",async t=>{
            await Attack(t,"cheer",H(12,17),3);
            if(W && Creature.IsAlive)await Give<FrailPower>(t,1);
        },W?[Many(H(12,17),()=>3),new DebuffIntent()]:[Many(H(12,17),()=>3)]);
        int start=H(3,6);
        var seven=new MoveState("SEVEN_MOVE",t=>Volley(t,Enumerable.Range(start,7)
            .Select(n=>new Part(n,1,"cheer")).ToArray()),new Crescendo(start));
        var last=Shout("LAST_MOVE",H(52,76));
        bow.FollowUpState=first;first.FollowUpState=second;second.FollowUpState=seven;
        seven.FollowUpState=last;last.FollowUpState=first;
        return Cycle([stomp,clap,shout],bow,first,second,seven,last,Hit("ECHO","stomp",H(13,19)));
    }
}

public sealed class AgentJay : LateActor
{
    public override float DeathAnimLengthOverride => 1.05f;
    protected override string Art=>"agent";
    public override int MinInitialHp=>Rules.Hp(264,510);
    protected override Task Rule()=>Task.CompletedTask;
    private Dictionary<ulong,int> steps=new();
    protected override void DeepCloneFields(){base.DeepCloneFields();steps=new();}
    private int Bar=>W?4:3;
    private int Chase=>W?3:2;
    private int Main=>H(20,30);
    private int Extra=>H(8,10);
    private bool Frozen(ulong id)=>steps.GetValueOrDefault(id)==Bar;
    private ulong LocalId=>LocalContext.GetMe(CombatState)?.NetId??0;
    internal int Remaining=>Bar-steps.GetValueOrDefault(LocalId);
    protected override int[] Display=>!IsMutable || Creature.CombatState==null || NextMove.Id!="POSE_MOVE" ? [] :
        [Bar,steps.GetValueOrDefault(LocalId),..CombatState.Players.Where(p=>p.Creature.IsAlive)
            .Select(p=>Frozen(p.NetId)?1:0)];

    internal override void OnPlan(string previous)
    {
        if(NextMove.Id=="POSE_MOVE")steps.Clear();
    }

    public override async Task BeforeCardPlayed(CardPlay play)
    {
        if(!Creature.IsAlive || !Showing("POSE") || !PippiBalance.IsManual(play))return;
        ulong id=play.Player.NetId;
        steps[id]=steps.GetValueOrDefault(id)%Bar+1;
        await Changed(Frozen(id)?"clear":"tick");
    }

    internal override IReadOnlyList<AbstractIntent> DisplayIntents(MoveState move)=>
        move.Id=="POSE_MOVE" && Creature.CombatState!=null && Frozen(LocalId) && !MainMenuAim.PickingUp(Creature)?[One(Main)]:move.Intents;

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var point=Hit("POINT","point",H(18,26));
        var dance=new MoveState("DANCE_MOVE",async t=>{
            await Attack(t,"dance",H(5,7),W?5:4);
            if(Creature.IsAlive)await Apply<FreezePosePower>();
        },Many(H(5,7),()=>W?5:4));
        var pose=new MoveState("POSE_MOVE",async t=>{
            var chase=t.Where(c=>c.IsAlive && c.Player!=null && !Frozen(c.Player.NetId)).ToArray();
            await Volley(t,new Part(Main,1,"pose"),new Part(Extra,chase.Length==0?0:Chase,"dance",chase));
            if(!Creature.IsAlive)return;
            if(Creature.GetPower<FreezePosePower>() is {} posePower)await PowerCmd.Remove(posePower);
            steps.Clear();
        },One(Main),Many(Extra,()=>Chase));
        return Cycle([point,dance,pose],Hit("ECHO","point",H(12,17)));
    }
}

public sealed class Chirou : LateActor
{
    protected override string Art=>"chirou";
    public override float DeathAnimLengthOverride => 2.14f;
    public override int MinInitialHp=>Rules.Hp(416,816);
    protected override Task Rule()=>Task.CompletedTask;
    private static bool LightChart=>Rules.Light && !W;
    private int size,pattern,cycle;
    internal bool Missed {get;private set;}
    private bool Complete=>size>0 && CombatState.Players.Where(p=>p.Creature.IsAlive).All(p=>NextFor(p.NetId)==null);
    private bool Perfect=>!Missed && Complete;
    private Dictionary<ulong,int> progress=new();
    protected override void DeepCloneFields(){base.DeepCloneFields();progress=new();}
    private ulong LocalId=>LocalContext.GetMe(CombatState)?.NetId??0;
    private int Judged=>size==0 ? 0 : progress.GetValueOrDefault(LocalId);
    internal CardType? NextFor(ulong id)
    {
        int at=progress.GetValueOrDefault(id);
        if(at>=size)return null;
        return (pattern & (1<<at))==0 ? CardType.Attack : CardType.Skill;
    }
    internal CardType? LocalNext=>size>0?NextFor(LocalId):null;
    private void RefreshCosts()
    {
        foreach(var player in CombatState.Players)
            if(player.PlayerCombatState?.Hand is {} hand)
                foreach(var card in hand.Cards.ToArray())card.InvokeEnergyCostChanged();
    }
    private bool second,planned,cutSecond;
    private int Barrage=>3+(W?1:0)+(planned?1:0);
    private int Shard=>H(7,10);
    private int Big=>cutSecond?H(LightChart?56:36,52):H(LightChart?48:32,46);
    private int Bonus=>cutSecond?12:8;
    private int Announced=>Big+(LightChart && size>0 && !Perfect?Bonus:0);
    protected override int[] Display=>Judged==size && !Missed?[]:
        [size,Judged,(1<<Judged)-1,pattern,cutSecond?1:0,Missed?1:0];
    internal override void OnPlan(string previous)
    {
        second|=Phase!=0;
        if(previous!="STUNNED")planned=second;
        if(size>0)RefreshCosts();
    }

    public override async Task BeforeCardPlayed(CardPlay play)
    {
        if(!Creature.IsAlive || !Showing("FACET") || !PippiBalance.IsManual(play))return;
        var id=play.Player.NetId;
        if(NextFor(id) is not {} expected)return;
        if(play.Card.Type!=expected)
        {
            // A mistake breaks this chart's perfect judgement, not its remaining discounts.
            if(LightChart && !Missed)
            {
                Missed=true;
                Creature.GetPower<GemJudgementPower>()?.Refresh();
                await Changed();
            }
            return;
        }
        progress[id]=progress.GetValueOrDefault(id)+1;
        if(Complete && Creature.GetPower<GemJudgementPower>() is {} power)await PowerCmd.Remove(power);
        RefreshCosts();
        await Changed(NextFor(id)==null && !Missed?"clear":"gem");
    }
    public override async Task AfterCurrentHpChanged(Creature c,decimal delta)
    {
        if(c!=Creature || !c.IsAlive || c.CombatState==null)return;
        second|=Phase!=0;
        await Changed();
    }
    private Task Cut(IReadOnlyList<Creature> _) => Gesture("cut",[],async ()=>{
        second|=Phase!=0;
        cutSecond=second;
        Missed=false;
        size=3+(LightChart || W?1:0)+(cutSecond?1:0);
        pattern=new[]{0b10010,0b01101,0b11001,0b00110}[cycle++%4];
        progress.Clear();
        await Apply<GemJudgementPower>();
        RefreshCosts();
        await Block(Creature,LightChart?(cutSecond?100:50):T(20,32)+(W?9:0));
        Sync(Stage);
    });
    private async Task Finish(IReadOnlyList<Creature> t)
    {
        bool perfect=Perfect;
        size=0;Missed=false;progress.Clear();
        if(Creature.GetPower<GemJudgementPower>() is {} power)await PowerCmd.Remove(power);
        RefreshCosts();Sync(Stage);
        if(perfect)await Gesture("perfect",[],async ()=>{
            if(LightChart)await CreatureCmd.Heal(Creature,PippiBalance.BossHealing(CombatState,30));
        });
        else if(LightChart && Creature.IsAlive)
            await PowerCmd.Apply<VigorPower>(Context(),Creature,Bonus,Creature,null);
        if(Creature.IsAlive)await Attack(t,"facet",Big);
    }
    internal override IReadOnlyList<AbstractIntent> DisplayIntents(MoveState move)=>move.Id switch {
        "FACET_MOVE" when LightChart && Perfect=>[One(Big),new HealIntent()],
        "DON_MOVE" when !planned=>[One(H(17,24))],
        _=>move.Intents
    };
    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        int Don()=>planned?H(11,15):H(17,24);
        var centre=new MoveState("DON_MOVE",t=>Attack(t,"don",Don(),planned?2:1),
            TempoForecast.Counted(()=>Don(),()=>planned?2:1));
        var rim=Series("RIM","rim",Shard,()=>Barrage);
        var cut=new MoveState("CUT_MOVE",Cut,new DefendIntent());
        var finish=new MoveState("FACET_MOVE",Finish,new SingleAttackIntent(()=>Announced));
        return Cycle([centre,rim,cut,finish],Hit("ECHO","don",H(11,15)));
    }
}

public sealed class Taikonator : LateActor
{
    public override float DeathAnimLengthOverride => 5.36f;
    protected override string Art=>"taiko";
    public override int MinInitialHp=>Rules.Hp(704,1392);
    protected override Task Rule()=>Task.CompletedTask;
    internal int Durability=>Math.Max(0,balloon-pops);
    private int balloon,pops,gear,planned,earlyHits;
    private static bool LightRoll=>Rules.Light && !W;
    internal int Remaining=>Math.Max(0,Roll-earlyHits);
    internal bool Rolling=>LightRoll && Showing("ROLL") && Remaining>0;
    private bool Open=>balloon>0 && pops<balloon;
    private int Fist=>H(32,48);
    private int Roll=>5+planned+(W?1:0);
    private int Pair=>H(17,26)+planned*3;
    private int Bass=>H(43,64)+planned*T(4,6);
    private int Gain=>T(3,5)+(W?1:0);
    internal override int GainBeforeBonus(string id)=>id=="BASS_MOVE"?Gain:0;
    protected override int[] Display=>[balloon,pops,gear,planned,Rolling?Roll:0,earlyHits];

    public override async Task AfterSideTurnStart(CombatSide side,IReadOnlyList<Creature> units,ICombatState combat)
    {
        await base.AfterSideTurnStart(side,units,combat);
        if(side!=CombatSide.Player || !Creature.IsAlive || !LightRoll)return;
        if(Rolling && !Creature.HasPower<TaikoRollPower>())await Apply<TaikoRollPower>();
        if(!Rolling && Creature.GetPower<TaikoRollPower>() is {} stale)await PowerCmd.Remove(stale);
    }
    public override async Task AfterCardPlayedLate(PlayerChoiceContext ctx,CardPlay play)
    {
        // Wait for the last resolution of the manual play. All players share the announced roll.
        if(play.IsAutoPlay || play.Card.IsDupe || !play.IsLastInSeries || !Creature.IsAlive ||
            Creature.CombatState?.CurrentSide!=CombatSide.Player || CombatManager.Instance.IsOverOrEnding || !Rolling)return;
        int offset=earlyHits++;
        if(Creature.GetPower<TaikoRollPower>() is {} roll)
        {
            if(Remaining==0)await PowerCmd.Remove(roll);
            else roll.Refresh();
        }
        if(!Creature.IsAlive || CombatManager.Instance.IsOverOrEnding)return;
        await Attack(CombatState.PlayerCreatures.ToArray(),"roll",H(6,9),beatOffset:offset,sequenceLength:Roll);
        if(Creature.IsAlive && Creature.CombatState!=null && !CombatManager.Instance.IsOverOrEnding)await Changed();
    }

    private void Shift()
    {
        if(Creature.MaxHp<=0)return;
        gear=Math.Max(gear,Creature.CurrentHp*3<=Creature.MaxHp?2:Creature.CurrentHp*3<=2*Creature.MaxHp?1:0);
    }
    internal override void OnPlan(string previous)
    {
        Shift();
        if(previous!="STUNNED")
        {
            planned=gear;
            if(NextMove.Id=="ROLL_MOVE")earlyHits=0;
        }
        if(NextMove.Id=="CRUSH_MOVE" && balloon==0)Switch("BALLOON");
        // Gear two drops the recovery beat. Gear three folds inflation into the roll.
        if(NextMove.Id=="BASS_MOVE" && planned>=1 && previous=="CRUSH_MOVE")Switch("PAIR");
    }
    public override async Task AfterCurrentHpChanged(Creature c,decimal delta)
    {
        if(c!=Creature || !c.IsAlive || c.CombatState==null)return;
        Shift();
        await Changed();
    }
    public override async Task AfterDamageReceived(PlayerChoiceContext ctx,Creature target,DamageResult result,
        ValueProp props,Creature? dealer,CardModel? cardSource)
    {
        if(target!=Creature || !Creature.IsAlive || !Open || !Showing("CRUSH") ||
            dealer?.Side==Creature.Side || result.TotalDamage<=0)return;
        pops+=Math.Min(Durability,(int)result.TotalDamage);
        if(!Open && Creature.GetPower<DrumBalloonPower>() is {} power)await PowerCmd.Remove(power);
        await Changed(Open?"rubber":"pop");
    }
    internal Task PreparePracticeBalloon() => Inflate([]);
    private Task Inflate(IReadOnlyList<Creature> _) => Gesture("balloon",[],()=>{
        Shift();
        int perPlayer=T(96,168)+gear*T(18,30)+(W?30:0)+(Dread?18:0);
        balloon=perPlayer*Math.Max(1,CombatState.PlayerCreatures.Count(c=>c.IsAlive));
        pops=0;Sync(Stage);return Apply<DrumBalloonPower>();
    });
    internal override IReadOnlyList<AbstractIntent> DisplayIntents(MoveState move)=>move.Id switch {
        "CRUSH_MOVE" when balloon>0&&!Open=>[One(Fist)],
        "ROLL_MOVE" when LightRoll && Remaining==0=>planned==2?[new BuffIntent()]:[new StunIntent()],
        "ROLL_MOVE" when LightRoll && Remaining==1=>planned==2?[One(H(6,9)),new BuffIntent()]:[One(H(6,9))],
        "ROLL_MOVE" when planned==2=>[..move.Intents,new BuffIntent()],
        _=>move.Intents
    };
    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var pair=new MoveState("PAIR_MOVE",t=>Attack(t,"pair",Pair,2),TempoForecast.Counted(()=>Pair,()=>2));
        var roll=new MoveState("ROLL_MOVE",async t=>{
            bool fast=planned==2;
            if(Creature.GetPower<TaikoRollPower>() is {} power)await PowerCmd.Remove(power);
            Sync(Stage);
            if(Remaining>0)await Attack(t,"roll",H(6,9),Remaining,beatOffset:earlyHits,sequenceLength:Roll);
            if(!Creature.IsAlive)return;
            if(fast)await Inflate(t);
            Follow(fast?"CRUSH_MOVE":"BALLOON_MOVE");
        },Many(H(6,9),()=>Remaining));
        var inflate=new MoveState("BALLOON_MOVE",Inflate,new BuffIntent());
        var slam=new MoveState("CRUSH_MOVE",async t=>{
            await Attack(t,"crush",Fist,Open?2:1);
            balloon=pops=0;Sync(Stage);
            if(Creature.IsAlive && Creature.GetPower<DrumBalloonPower>() is {} power)await PowerCmd.Remove(power);
        },Many(Fist,()=>Open?2:1));
        var bass=new MoveState("BASS_MOVE",async t=>{
            await Attack(t,"bass",Bass);
            if(Creature.IsAlive)await Strength(Creature,Gain);
        },new SingleAttackIntent(()=>Bass),new BuffIntent());
        return Cycle([pair,roll,inflate,slam,bass],Hit("ECHO","jab",H(16,24)));
    }
}
