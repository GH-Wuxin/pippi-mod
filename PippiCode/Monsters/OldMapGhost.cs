using MegaCrit.Sts2.Core.Nodes.Rooms;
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

public sealed class OldMapGhost : HiveActor
{
    protected override string Art=>"ghost";
    public override int MinInitialHp=>R.Hp(57,98);
    internal bool Right {get;set;}
    internal bool Pending {get;set;}
    internal bool Spent {get;set;}
    internal Vector2 Seat {get;set;}
    internal override bool Alternate=>Right;
    internal override bool Updated=>Pending;
    internal override bool Paired=>!Spent;
    internal override Creature? LinkTarget=>!Right&&!Spent&&IsMutable
        ?CombatState.Enemies.FirstOrDefault(c=>c.IsAlive&&c.Monster is OldMapGhost { Right:true }):null;
    private OldMapGhost? lostPartner;
    private int partnerMax;
    internal int ReturnHp=>lostPartner==null?0:R.ReturnHealth(partnerMax);
    protected override Task AddRule()=>Spent?Task.CompletedTask:Rule<GraveUpdatePower>();

    public override Task BeforeCombatStart()
    {
        Seat=Creature.GetCreatureNode()?.Position??Vector2.Zero;
        return base.BeforeCombatStart();
    }

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var rise=new MoveState("RISE_MOVE",t=>Attack(t,"rise",R.Hit(10,14)),One(R.Hit(10,14)));
        var fade=new MoveState("FADE_MOVE",_=>Gesture("fade",[],()=>Strength(Creature,R.GhostGain)),new BuffIntent());
        var dig=new MoveState("DIG_MOVE",t=>Attack(t,"dig",R.Hit(15,20)),One(R.Hit(15,20)));
        var revive=new MoveState("RETURN_MOVE",async _=>{
            if(lostPartner!=null)await Restore(lostPartner,partnerMax);
            lostPartner=null;
        },new SummonIntent());
        rise.FollowUpState=fade;fade.FollowUpState=dig;dig.FollowUpState=rise;revive.FollowUpState=rise;
        return new MonsterMoveStateMachine([rise,fade,dig,revive],Right&&!Pending?fade:rise);
    }
    protected override Task OnLoss(Creature dead)
    {
        if(!Spent && lostPartner==null && dead.Monster is OldMapGhost other && other!=this){
            lostPartner=other;
            partnerMax=dead.MaxHp;
        }
        return Task.CompletedTask;
    }

    public override async Task AfterSideTurnStart(CombatSide side,IReadOnlyList<Creature> units,ICombatState state)
    {
        if(side==CombatSide.Player && lostPartner!=null && !Spent && Creature.IsAlive && NextMove.Id!="STUNNED"){
            SetMoveImmediate(Move("RETURN_MOVE"),true);
            await Refresh();
        }
        await base.AfterSideTurnStart(side,units,state);
    }
    internal async Task Restore(OldMapGhost lost,int maximum)
    {
        if(Spent||!Creature.IsAlive||Creature.CombatState is not CombatState state||
            !state.Enemies.Contains(Creature)||!state.PlayerCreatures.Any(c=>c.IsAlive))return;
        Spent=true;
        await RemoveRule<GraveUpdatePower>();
        Sync(Stage);
        if(!Creature.IsAlive)return;
        var restored=(OldMapGhost)ModelDb.Monster<OldMapGhost>().ToMutable();
        restored.Pending=restored.Spent=true;restored.Right=lost.Right;restored.Seat=lost.Seat;
        // The original maximum already includes party size, ascension and HR.
        var body=state.CreateCreature(restored,CombatSide.Enemy,null);
        body.SetMaxHpInternal(maximum);
        body.SetCurrentHpInternal(R.ReturnHealth(maximum));
        await CreatureCmd.Add(body);
        if(!restored.Right)state.SetEnemyIndex(body,0);
        if(body.GetCreatureNode() is {} node)
        {
            node.Position=lost.Seat;
            NCombatRoom.Instance?.UpdateCreatureNavigation();
        }
        restored.Sync(restored.Stage);
        restored.Stage?.Call("republish");
        await restored.Refresh();
    }
}
