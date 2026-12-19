using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using MegaCrit.Sts2.Core.ValueProps;
using Pippi.PippiCode.Powers;

namespace Pippi.PippiCode.Monsters;

public sealed class ReturnSerpent : RhythmMonster
{
    protected override string Art => "serpent";
    public override int MinInitialHp => Rules.Hp(47, 54);
    protected override MonsterMoveStateMachine GenerateMoveStateMachine() => Loop(
        new MoveState("SLIDE_MOVE", t => Attack(t, "slide", Rules.Hit(6,7)), One(Rules.Hit(6,7))),
        new MoveState("REVERSE_MOVE", _ => Gesture("reverse", [], async () =>
        {
            await Block(Creature, Rules.Tier(6,8));
        }), new DefendIntent()),
        new MoveState("BITE_MOVE", t => Attack(t, "bite", Rules.Hit(6,7), Rules.DoubleHits,
            i => i % 2 == 0 ? "bite" : "snap"), Many(Rules.Hit(6,7), () => Rules.DoubleHits)));
}

public sealed class SliderLouse : RhythmMonster
{
    internal bool OpensWithBounce { get; set; }
    protected override string Art => "tick";
    public override int MinInitialHp => Rules.Hp(11, 13);
    internal override bool WillSupport(Creature target) =>
        NextMove.Id == "POLISH_MOVE" && target.Monster is ReturnSerpent;

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var polish = new MoveState("POLISH_MOVE", Polish, new BuffIntent());
        var bounce = new MoveState("BOUNCE_MOVE", t => Attack(t, "bounce", Rules.Hit(3,3)), One(Rules.Hit(3,3)));
        var check=new ConditionalBranchState("CHECK_SERPENT");
        bounce.FollowUpState=check;polish.FollowUpState=bounce;
        check.AddState(polish,()=>Friends().Any(c=>c.Monster is ReturnSerpent));
        check.AddState(bounce,()=>true);
        return new MonsterMoveStateMachine([polish,bounce,check],OpensWithBounce?bounce:polish);
    }

    public override async Task AfterDeath(PlayerChoiceContext ctx,Creature dead,CardModel? source,bool prevented,float duration)
    {
        if(prevented || dead.Monster is not ReturnSerpent || !Creature.IsAlive || NextMove.Id!="POLISH_MOVE")return;
        SetMoveImmediate(Move("BOUNCE_MOVE"),true);
        await Refresh();
    }
    internal override void Sync(Godot.Node2D? stage)
    {
        base.Sync(stage);
        if(stage==null || !stage.IsInsideTree() || !IsMutable || Creature.CombatState==null)return;
        var serpent=Friends().Select(c=>c.Monster).OfType<ReturnSerpent>().FirstOrDefault()?.Stage;
        stage.Set("support_target",serpent==null?default(Godot.Variant):Godot.Variant.From(serpent));
    }
    private Task Polish(IReadOnlyList<Creature> _)
    {
        var target = Friends().FirstOrDefault(c => c.Monster is ReturnSerpent);
        if(target==null)return Task.CompletedTask;
        return Gesture("polish", [target], async () =>
        {
            BeginSupport();
            if(target.IsAlive)await PowerCmd.Apply<VigorPower>(Context(),target,Rules.Support,Creature,null);
        });
    }
}

public sealed class StackedBug : RhythmMonster
{
    protected override string Art => "stack";
    public override int MinInitialHp => Rules.Hp(67, 80);
    private bool entered;
    internal override int Count => !IsMutable || !entered ? Rules.Layers : Creature.GetPowerAmount<CircleStackPower>();
    private int Hits => Math.Max(1, Count);

    public override async Task AfterAddedToRoom()
    {
        await base.AfterAddedToRoom();
        await StackUp();
        entered = true;
        Sync(Stage);
    }

    private async Task StackUp()
    {
        int needed = Rules.Layers - Creature.GetPowerAmount<CircleStackPower>();
        if (needed > 0) await PowerCmd.Apply<CircleStackPower>(Context(), Creature, needed, Creature, null);
        Sync(Stage);
    }

    protected override MonsterMoveStateMachine GenerateMoveStateMachine() => Loop(
        new MoveState("JUMP_MOVE", Jump, Many(Rules.Hit(4,5), () => Hits)),
        new MoveState("BASE_MOVE", t => Attack(t, "base", Rules.Hit(9,11)), One(Rules.Hit(9,11))),
        new MoveState("RESTACK_MOVE", _ => Gesture("restack", [], async () =>
        {
            await StackUp();
            await Strength(Creature, Rules.Tier(2,3));
        }), new BuffIntent()));

    private async Task Jump(IReadOnlyList<Creature> targets)
    {
        int hits = Hits;
        await Attack(targets, "jump", Rules.Hit(4,5), hits);
        if (!Creature.IsAlive) return;
        await PowerCmd.Remove(Creature.GetPower<CircleStackPower>());
        Sync(Stage);
    }
}

public sealed class CircleStackPower : PippiPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;
    protected override string SmartDescriptionLocKey=>IsMutable && Amount<=1 ? Id.Entry+".last" : base.SmartDescriptionLocKey;
    public override string CustomPackedIconPath => MainFile.ResPath + "/images/monsters/ensemble/stack_icon.png";
    public override string CustomBigIconPath => CustomPackedIconPath;

    public override async Task AfterDamageReceived(PlayerChoiceContext context, Creature target, DamageResult result,
        ValueProp props, Creature? dealer, CardModel? cardSource)
    {
        // The per-hit hook also sees zero HP loss from native Block and HD.
        if (target != Owner || dealer == null || dealer.Side == Owner.Side || !props.IsPoweredAttack() ||
            Amount <= 1 || Owner.Monster is not StackedBug bug || !Owner.IsAlive) return;
        // Updating the power can refresh the view before this task resumes.
        // Carry the old number so the detached disk keeps its own face.
        int removed = Amount;
        await PowerCmd.ModifyAmount(context, this, -1, Owner, null, silent: true);
        bug.Stage?.Call("shed",removed);
        await bug.Refresh();
    }
}
