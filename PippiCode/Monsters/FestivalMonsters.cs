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
        new MoveState("LIFT_MOVE",_=>Gesture("lift",[],()=>Strength(Creature,R.Tier(3,5))),new BuffIntent()),
        new MoveState("ACCENT_MOVE",t=>Attack(t,"accent",R.Hit(11,16),Hits,i=>"accent"+(i+1)),Many(R.Hit(11,16),()=>Hits)),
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
    protected override Task AddRule()=>Rule<KeyPartnerPower>();
    protected override Task OnLoss(Creature dead)=>RemoveRule<KeyPartnerPower>();
    internal override int GainAfter(string id)=>id=="PRESS_MOVE"&&!X?2:id=="SOLO_MOVE"&&X&&R.White?1:0;

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var press=X?new MoveState("PRESS_MOVE",Press,Many(R.Hit(6,8),()=>2)):
            new MoveState("PRESS_MOVE",Press,One(R.Hit(11,15)),new BuffIntent());
        var release=X?new MoveState("RELEASE_MOVE",Release,new DefendIntent()):
            new MoveState("RELEASE_MOVE",Release,new BuffIntent());
        var hits=Many(R.SoloHit(X),()=>R.Beats);
        var solo=X&&R.White?new MoveState("SOLO_MOVE",Solo,hits,new BuffIntent()):new MoveState("SOLO_MOVE",Solo,hits);
        var afterPress=new ConditionalBranchState("AFTER_PRESS");
        var afterRelease=new ConditionalBranchState("AFTER_RELEASE");
        press.FollowUpState=afterPress;release.FollowUpState=afterRelease;solo.FollowUpState=solo;
        afterPress.AddState(release,()=>Paired);afterPress.AddState(solo,()=>true);
        afterRelease.AddState(press,()=>Paired);afterRelease.AddState(solo,()=>true);
        return new MonsterMoveStateMachine([press,release,solo,afterPress,afterRelease],X?release:press);
    }
    private async Task Press(IReadOnlyList<Creature> t)
    {
        await Attack(t,"press",X?R.Hit(6,8):R.Hit(11,15),X?2:1,i=>i==0?"press":"tap");
        if(!X&&Creature.IsAlive)await Strength(Creature,2);
    }
    private async Task Release(IReadOnlyList<Creature> _)
    {
        var keys=Friends().Where(c=>c.Monster is Keycap).ToArray();
        await Gesture("release",keys,async ()=>{
            if(X){foreach(var c in keys)if(c.IsAlive)await Block(c,R.KeyBlock);}
            else await PowerCmd.Apply<VigorPower>(Context(),Creature,R.KeyVigor,Creature,null);
        });
    }
    private async Task Solo(IReadOnlyList<Creature> t)
    {
        await Attack(t,"solo",R.SoloHit(X),R.Beats,i=>i==0?"solo":"tap");
        if(X&&R.White&&Creature.IsAlive)await Strength(Creature,1);
    }
}
public sealed class ZKey : Keycap { protected override bool X=>false; }
public sealed class XKey : Keycap { protected override bool X=>true; }
