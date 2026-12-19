using Godot;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using MegaCrit.Sts2.Core.Nodes.Rooms;

namespace Pippi.PippiCode.Monsters;

public sealed class HungryPlatter : HiveEliteActor
{
    protected override string Art => "plate";
    public override int MinInitialHp => Values.PlateHp;
    protected override Task AddRule() => Rule<FruitMealPower>();
    private bool fed;
    private Dictionary<ulong, int>? owed;
    private HangingCherry? Fruit => !IsMutable || Creature.CombatState == null ? null :
        CombatState.Enemies.FirstOrDefault(c => c.IsAlive && c.Monster is HangingCherry)?.Monster as HangingCherry;
    internal bool HasFruit => Fruit != null;
    protected override int Progress => fed ? 2 : HasFruit ? 1 : 0;

    public override async Task BeforeCombatStart()
    {
        await base.BeforeCombatStart();
        Place(initial: true);
    }

    internal void Place(bool initial)
    {
        if (Fruit is not { } fruit || Creature.GetCreatureNode() is not { } plate ||
            fruit.Creature.GetCreatureNode() is not { } cherry) return;
        if (initial) plate.Position = new Vector2((plate.Position.X + cherry.Position.X) * .5f, plate.Position.Y);
        // Two real, separately targetable creatures. Leave room for both
        // health bars, the plate's intent on the left and the fruit on the right.
        cherry.Position = plate.Position + new Vector2(122, -314);
        fruit.Attach(Stage, !initial);
        NCombatRoom.Instance?.UpdateCreatureNavigation();
    }

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var eat = new MoveState("CATCH_MOVE", Catch, One(Values.Catch), new BuffIntent());
        var leap = new MoveState("POUNCE_MOVE", t => Attack(t, "pounce", Values.Pounce, Values.Bites(fed),
            i => "pounce" + (i + 1)), Difficulty.TempoForecast.Counted(() => Values.Pounce, () => Values.Bites(fed)));
        var toss = new MoveState("TOSS_MOVE", Toss, new DefendIntent(), new SummonIntent());
        var graze = new MoveState("GRAZE_MOVE", t => Attack(t, "graze", Values.Graze), One(Values.Graze));
        eat.FollowUpState = leap;
        leap.FollowUpState = toss;
        toss.FollowUpState = eat;
        return new MonsterMoveStateMachine([eat, leap, toss, graze], eat);
    }

    internal override IReadOnlyList<AbstractIntent> DisplayIntents(MoveState move)=>
        move.Id=="CATCH_MOVE" && !HasFruit ? [One(Values.Catch)] : move.Intents;
    private async Task Catch(IReadOnlyList<Creature> targets)
    {
        var marked = Fruit;
        await Attack(targets, "catch", Values.Catch);
        if (!Creature.IsAlive) return;
        if (marked == null || Fruit != marked)
        {
            Stage?.Call("miss");
            return;
        }
        await Gesture("swallow", [], async () =>
        {
            if (Fruit != marked) return;
            await CreatureCmd.Escape(marked.Creature);
            fed = true;
            Sync(Stage);
            await RemoveRule<FruitMealPower>();
        });
    }

    private Task Toss(IReadOnlyList<Creature> targets) => Gesture("toss", [], async () =>
    {
        await Block(Creature, Values.Guard);
        if (!Creature.IsAlive) return;
        fed = false;
        if (!HasFruit)
        {
            await CreatureCmd.Add<HangingCherry>(CombatState);
            Place(initial: false);
            if(HasFruit && Creature.GetPower<FruitMealPower>()==null)await Rule<FruitMealPower>();
        }
        Sync(Stage);
    });

    public override async Task AfterDeath(PlayerChoiceContext context, Creature dead, CardModel? source,
        bool prevented, float duration)
    {
        // The game kills surviving minions when the platter dies. Only a live platter awards a draw.
        if (prevented || !Creature.IsAlive || dead.Monster is not HangingCherry fruit || !fruit.Claim()) return;
        await RemoveRule<FruitMealPower>();
        Sync(Stage);
        await Refresh();
        var state = CombatState;
        foreach (var player in state.Players.Where(p => p.Creature.IsAlive).ToArray())
        {
            if (state.CurrentSide == CombatSide.Player)
                await CardPileCmd.Draw(context, 1, player);
            else
                (owed ??= new())[player.NetId] = owed.GetValueOrDefault(player.NetId) + 1;
        }
    }

    // This hook runs after the normal hand has actually been dealt. Avoid
    // changing hand size or drawing during an enemy-side death reaction.
    public override async Task AfterPlayerTurnStartEarly(PlayerChoiceContext context, Player player)
    {
        if (owed != null && owed.Remove(player.NetId, out int cards) && player.Creature.IsAlive)
            await CardPileCmd.Draw(context, cards, player);
    }
}

public sealed class HangingCherry : HiveEliteActor
{
    protected override string Art => "cherry";
    public override int MinInitialHp => Values.CherryHp;
    protected override async Task AddRule()
    {
        await Rule<PickCherryPower>();
        await Rule<MinionPower>();
    }

    private bool claimed;
    private sealed class FallingIntent : StunIntent
    {
        protected override string IntentPrefix => "PIPPI-FALLING_CHERRY";
        public override string GetAnimation(IEnumerable<Creature> targets, Creature owner) => "stun";
    }
    internal bool Claim()
    {
        if (claimed) return false;
        claimed = true;
        return true;
    }
    public override Task AfterAddedToRoom()
    {
        // The room has already created the target. Place it before applying
        // powers can yield a frame at the enemy container's origin.
        if (CombatState.CurrentSide == CombatSide.Enemy)
            CombatState.Enemies.Select(c => c.Monster).OfType<HungryPlatter>().FirstOrDefault()?.Place(initial: false);
        return base.AfterAddedToRoom();
    }
    internal void Attach(Node2D? plate, bool tossed)
    {
        if (plate != null) Stage?.Call("attach", plate, tossed);
    }
    protected override MonsterMoveStateMachine GenerateMoveStateMachine() =>
        Loop(new MoveState("FALL_MOVE", _ => Task.CompletedTask, new FallingIntent()));
}
