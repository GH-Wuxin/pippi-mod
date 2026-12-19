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

public sealed class FestivalDrum : HiveActor
{
    protected override string Art=>"giant";
    public override int MinInitialHp=>R.Hp(89,149);
    internal override bool Paired=>IsMutable && CombatState.Enemies.Any(c=>c!=Creature&&c.IsAlive);
    private int Hits=>R.LinkedHits(Paired);
    protected override Task AddRule()=>Rule<DrumPartnerPower>();
    protected override Task OnLoss(Creature dead)=>Paired?Task.CompletedTask:RemoveRule<DrumPartnerPower>();
    protected override MonsterMoveStateMachine GenerateMoveStateMachine()=>Loop(
        new MoveState("LIFT_MOVE",_=>Gesture("lift",[],()=>Block(Creature,R.Tier(8,12))),new DefendIntent()),
        new MoveState("ACCENT_MOVE",t=>Attack(t,"accent",R.Hit(6,9),Hits,i=>"accent"+(i+1)),Many(R.Hit(6,9),()=>Hits)),
        new MoveState("BOOM_MOVE",t=>Attack(t,"boom",R.Hit(14,19)),One(R.Hit(14,19))));
}

public sealed class RollGrub : HiveActor
{
    protected override string Art=>"roll_grub";
    public override int MinInitialHp=>R.Hp(62,103);
    protected override Task AddRule()=>Rule<DrumrollPower>();
    private int length=3;
    internal override int Count=>length;
    internal override int BonusHits(string id,int hits)=>id=="GROW_MOVE"?R.Longer(length):length;
    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var roll=new MoveState("DRUMROLL_MOVE",t=>Attack(t,"beat",R.RollHit,length,i=>"beat"+(i+1)),Many(R.RollHit,()=>length));
        var grow=new MoveState("GROW_MOVE",Grow,One(R.Hit(11,16)),new BuffIntent());
        var choose=new ConditionalBranchState("CHOOSE");
        var coin=new RandomBranchState("COIN");
        roll.FollowUpState=grow.FollowUpState=choose;
        choose.AddState(roll,()=>length>=7);
        choose.AddState(grow,()=>MoveStateMachine?.StateLog.Count==1);
        choose.AddState(coin,()=>true);
        coin.AddBranch(roll,2);coin.AddBranch(grow,2);
        return new MonsterMoveStateMachine([roll,grow,choose,coin],roll);
    }
    private async Task Grow(IReadOnlyList<Creature> t)
    {
        await Attack(t,"grow",R.Hit(11,16));
        if(!Creature.IsAlive)return;
        length=R.Longer(length);
        Sync(Stage);
    }
}

public abstract class Keycap : HiveActor
{
    protected abstract bool X {get;}
    protected override string Art=>X?"key_x":"key_z";
    public override int MinInitialHp=>X?R.Hp(62,106):R.Hp(71,122);
    internal override bool Alternate=>X;
    internal override bool Paired=>IsMutable && CombatState.Enemies.Any(c=>c!=Creature&&c.IsAlive&&c.Monster is Keycap);
    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var press=X?new MoveState("PRESS_MOVE",Press,Many(R.Hit(6,8),()=>2)):
            new MoveState("PRESS_MOVE",Press,One(R.Hit(11,15)));
        var release=X?new MoveState("RELEASE_MOVE",Release,new DefendIntent()):
            new MoveState("RELEASE_MOVE",Release,new BuffIntent());
        return X?Loop(release,press):Loop(press,release);
    }
    private async Task Press(IReadOnlyList<Creature> t)
    {
        await Attack(t,"press",X?R.Hit(6,8):R.Hit(11,15),X?2:1,i=>i==0?"press":"tap");
    }
    private async Task Release(IReadOnlyList<Creature> _)
    {
        var keys=Friends().Where(c=>c.Monster is Keycap).ToArray();
        await Gesture("release",keys,async ()=>{
            if(X){foreach(var c in keys)if(c.IsAlive)await Block(c,R.KeyBlock);}
            else await PowerCmd.Apply<VigorPower>(Context(),Creature,R.KeyVigor,Creature,null);
        });
    }

}
public sealed class ZKey : Keycap { protected override bool X=>false; }
public sealed class XKey : Keycap { protected override bool X=>true; }
