using Godot;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Cards;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.MonsterMoves;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using MegaCrit.Sts2.Core.ValueProps;
using Pippi.PippiCode.Difficulty;
using Pippi.PippiCode.Powers;

namespace Pippi.PippiCode.Monsters;

public sealed class DashCherry : HiveActor
{
    protected override string Art=>"cherry";
    public override int MinInitialHp=>R.Hp(43,69);
    internal RollingOrange? Link {get;set;}
    internal override Creature? LinkTarget => IsMutable && Link!=null
        ? CombatState.Enemies.FirstOrDefault(c=>c.Monster==Link && c.IsAlive) : null;
    internal override bool Paired=>LinkTarget!=null;
    private int Hits=>R.LinkedHits(Paired);
    internal override int GainAfter(string id)=>id=="RUN_MOVE"?R.Tier(2,3):0;
    protected override Task AddRule()=>Rule<DashLinkPower>();
    protected override Task OnLoss(Creature dead)=>dead.Monster==Link?RemoveRule<DashLinkPower>():Task.CompletedTask;
    protected override MonsterMoveStateMachine GenerateMoveStateMachine()=>Loop(
        new MoveState("RUN_MOVE",Run,One(R.Hit(7,9)),new BuffIntent()),
        new MoveState("DIVE_MOVE",Dive,Many(R.Hit(6,8),()=>Hits)));
    private async Task Run(IReadOnlyList<Creature> t)
    {
        await Attack(t,"run",R.Hit(7,9));
        if(Creature.IsAlive)await Strength(Creature,R.Tier(2,3));
    }
    private Task Dive(IReadOnlyList<Creature> t)=>Attack(t,"dive",R.Hit(6,8),Hits,i=>"dive"+(i+1));
}

public sealed class RollingOrange : HiveActor
{
    internal bool High {get;set;}
    internal bool Medley {get;set;}
    private int ClimbGain=>Medley?Rules.Tier(4,5):R.Climb;
    protected override string Art=>"orange";
    public override int MinInitialHp=>Medley?Rules.Hp(39,69):R.Hp(33,52);
    internal override bool Alternate=>High;
    internal override bool Paired=>IsMutable && CombatState.Enemies.Any(c=>c.IsAlive && c.Monster is DashCherry d && d.Link==this);
    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        int H1=Rules.Hit(4,6),H2=Rules.Hit(16,23);
        var roll=new MoveState("ROLL_MOVE",t=>Attack(t,"roll",Medley?H1:R.Hit(7,10)),One(Medley?H1:R.Hit(7,10)));
        var drop=new MoveState("DROP_MOVE",t=>Attack(t,"drop",Medley?H2:R.Hit(11,15)),One(Medley?H2:R.Hit(11,15)));
        var climb=new MoveState("CLIMB_MOVE",_=>Gesture("climb",[],Climb),new BuffIntent());
        if(Medley){
            var wait=new MoveState("REST_MOVE",_=>Task.CompletedTask,new StunIntent());
            return Loop(wait,climb,drop,roll);
        }
        return High?Loop(climb,roll,drop):Loop(roll,drop,climb);
    }
    private async Task Climb()
    {
        if(Medley){await PowerCmd.Apply<VigorPower>(Context(),Creature,ClimbGain,Creature,null);return;}
        await Strength(Creature,ClimbGain);
        if(R.White)await PowerCmd.Apply<VigorPower>(Context(),Creature,ClimbGain,Creature,null);
    }
}

public sealed class BananaBunch : HiveActor
{
    internal bool Ripe {get;set;}
    private bool caught;
    protected override string Art=>"banana";
    public override int MinInitialHp=>R.Hp(44,72);
    internal override bool Alternate=>Ripe;
    protected override Task AddRule()=>Rule<BananaCatchPower>();
    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var ripen=new MoveState("RIPEN_MOVE",_=>Gesture("ripen",[],()=>Strength(Creature,2)),new BuffIntent());
        var rain=new MoveState("RAIN_MOVE",t=>Attack(t,"rain",R.RollHit,R.Beats+1,i=>"rain"+(i+1)),Many(R.RollHit,()=>R.Beats+1));
        var extra=new MoveState("ONE_MOVE",t=>Attack(t,"one",R.RollHit),One(R.RollHit));
        ripen.FollowUpState=rain;rain.FollowUpState=ripen;
        return new MonsterMoveStateMachine([ripen,rain,extra],Ripe?rain:ripen);
    }
    public override async Task AfterDeath(PlayerChoiceContext ctx,Creature dead,CardModel? source,bool prevented,float duration)
    {
        if(prevented || dead!=Creature || caught)return;
        caught=true;
        foreach(var p in CombatState.PlayerCreatures.Where(c=>c.IsAlive).ToArray())
            await CreatureCmd.GainBlock(p,R.BananaBlock,ValueProp.Unpowered,null,fast:true);
    }
}
