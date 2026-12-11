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
        var seven=Series("SEVEN","cheer",H(6,9),()=>7);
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
    protected override Task Rule()=>Apply<FreezePosePower>();
    private readonly Dictionary<ulong,int> steps=new();
    private int Bar=>W?4:3;
    private int Chase=>W?3:2;
    private int Main=>H(38,56);
    private int Extra=>H(10,15);
    private bool Frozen(ulong id)=>steps.GetValueOrDefault(id)==Bar;
    private ulong LocalId=>LocalContext.GetMe(CombatState)?.NetId??0;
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
        move.Id=="POSE_MOVE" && Frozen(LocalId)?[One(Main),new BuffIntent()]:move.Intents;

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var point=Hit("POINT","point",H(22,33));
        var dance=Series("DANCE","dance",H(7,10),()=>W?6:5);
        var pose=new MoveState("POSE_MOVE",async t=>{
            var chase=t.Where(c=>c.IsAlive && c.Player!=null && !Frozen(c.Player.NetId)).ToArray();
            await Volley(t,new Part(Main,1,"pose"),new Part(Extra,chase.Length==0?0:Chase,"dance",chase));
            if(!Creature.IsAlive)return;
            await Gesture("spin",[],()=>Strength(Creature,T(3,4)));
            steps.Clear();
        },One(Main),Many(Extra,()=>Chase),new BuffIntent());
        return Cycle([point,dance,pose],Hit("ECHO","point",H(12,17)));
    }
}

public sealed class Chirou : LateActor
{
    protected override string Art=>"chirou";
    public override float DeathAnimLengthOverride => 2.14f;
    public override int MinInitialHp=>Rules.Hp(416,816);
    protected override Task Rule()=>Apply<GemJudgementPower>();
    private int size,judged,matched,pattern,cycle;
    private bool second,planned,cutSecond;
    private int Left=>size-System.Numerics.BitOperations.PopCount((uint)matched);
    private int Barrage=>3+(W?1:0)+(planned?1:0);
    private int Shard=>H(7,10);
    private int Big=>cutSecond?H(36,52):H(32,46);
    private int Gain=>T(3,5)+(Dread?1:0);
    internal override int GainBeforeBonus(string id)=>id=="FACET_MOVE"?Gain:0;
    protected override int[] Display=>[size,judged,matched,pattern,(size>0?cutSecond:second)?1:0];

    internal override void OnPlan(string previous)
    {
        second|=Phase!=0;
        if(previous!="STUNNED")planned=second;
    }

    public override async Task BeforeCardPlayed(CardPlay play)
    {
        if(!Creature.IsAlive || !Showing("FACET") || judged>=size || !PippiBalance.IsManual(play))return;
        int colour=play.Card.Type switch {CardType.Attack=>0,CardType.Skill=>1,_=>-1};
        if(colour<0)return;
        bool hit=((pattern>>judged)&1)==colour;
        if(hit)matched|=1<<judged;
        judged++;
        await Changed(Left==0?"clear":hit?"gem":"bad");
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
        size=3+(W?1:0)+(cutSecond?1:0);
        pattern=new[]{0b10010,0b01101,0b11001,0b00110}[cycle++%4];
        judged=matched=0;
        await Block(Creature,T(20,32)+(W?9:0));
        Sync(Stage);
    });
    private async Task Finish(IReadOnlyList<Creature> t)
    {
        var gems=new Part(Shard,Left,"gem");
        var note=new Part(Big,1,"facet");
        if(Left==0)await Gesture("perfect",[],()=>Task.CompletedTask);
        if(cutSecond)await Volley(t,note,gems);
        else await Volley(t,gems,note);
        size=judged=matched=0;
        if(Creature.IsAlive)await Strength(Creature,Gain);
    }
    private AbstractIntent[] Finale()
    {
        var note=One(Big);
        var gems=Many(Shard,()=>Left);
        if(Left==0)return [note,new BuffIntent()];
        return cutSecond?[note,gems,new BuffIntent()]:[gems,note,new BuffIntent()];
    }
    internal override IReadOnlyList<AbstractIntent> DisplayIntents(MoveState move)=>move.Id switch {
        "FACET_MOVE"=>Finale(),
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
        var finish=new MoveState("FACET_MOVE",Finish,new SingleAttackIntent(()=>Big),
            Many(Shard,()=>Left),new BuffIntent());
        return Cycle([centre,rim,cut,finish],Hit("ECHO","don",H(11,15)));
    }
}

public sealed class Taikonator : LateActor
{
    public override float DeathAnimLengthOverride => 5.36f;
    protected override string Art=>"taiko";
    public override int MinInitialHp=>Rules.Hp(704,1392);
    protected override Task Rule()=>Apply<DrumBalloonPower>();
    private int balloon,pops,gear,planned;
    private bool Open=>balloon>0 && pops<balloon;
    private int Fist=>H(32,48);
    private int Roll=>5+planned+(W?1:0);
    private int Pair=>H(17,26)+planned*3;
    private int Bass=>H(43,64)+planned*T(4,6);
    private int Gain=>T(3,5)+(W?1:0);
    internal override int GainBeforeBonus(string id)=>id=="BASS_MOVE"?Gain:0;
    protected override int[] Display=>[balloon,pops,gear,planned];

    private void Shift()
    {
        if(Creature.MaxHp<=0)return;
        gear=Math.Max(gear,Creature.CurrentHp*3<=Creature.MaxHp?2:Creature.CurrentHp*3<=2*Creature.MaxHp?1:0);
    }
    internal override void OnPlan(string previous)
    {
        Shift();
        if(previous!="STUNNED")planned=gear;
        if(NextMove.Id=="CRUSH_MOVE" && balloon==0)Switch("BALLOON");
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
            dealer?.IsPlayer!=true || cardSource?.Type!=CardType.Attack || result.TotalDamage<=0)return;
        pops++;
        await Changed(Open?"rubber":"pop");
    }
    private Task Inflate(IReadOnlyList<Creature> _) => Gesture("balloon",[],()=>{
        Shift();
        balloon=4+gear+(W?1:0)+(Dread?1:0)+Math.Max(0,CombatState.PlayerCreatures.Count(c=>c.IsAlive)-1)*2;
        pops=0;Sync(Stage);return Task.CompletedTask;
    });
    internal override IReadOnlyList<AbstractIntent> DisplayIntents(MoveState move)=>move.Id switch {
        "CRUSH_MOVE" when balloon>0&&!Open=>[One(Fist)],
        "ROLL_MOVE" when planned==2=>[..move.Intents,new BuffIntent()],
        _=>move.Intents
    };
    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var pair=new MoveState("PAIR_MOVE",t=>Attack(t,"pair",Pair,2),TempoForecast.Counted(()=>Pair,()=>2));
        var roll=new MoveState("ROLL_MOVE",async t=>{
            bool fast=planned==2;
            await Attack(t,"roll",H(6,9),Roll);
            if(!Creature.IsAlive)return;
            if(fast)await Inflate(t);
            Follow(fast?"CRUSH_MOVE":"BALLOON_MOVE");
        },Many(H(6,9),()=>Roll));
        var inflate=new MoveState("BALLOON_MOVE",Inflate,new BuffIntent());
        var slam=new MoveState("CRUSH_MOVE",async t=>{
            await Attack(t,"crush",Fist,Open?2:1);
            balloon=pops=0;Sync(Stage);
        },Many(Fist,()=>Open?2:1));
        var bass=new MoveState("BASS_MOVE",async t=>{
            await Attack(t,"bass",Bass);
            if(Creature.IsAlive)await Strength(Creature,Gain);
        },new SingleAttackIntent(()=>Bass),new BuffIntent());
        return Cycle([pair,roll,inflate,slam,bass],Hit("ECHO","jab",H(16,24)));
    }
}
