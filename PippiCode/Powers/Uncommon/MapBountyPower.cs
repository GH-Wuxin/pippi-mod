using Godot;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using Pippi.PippiCode.Character;

namespace Pippi.PippiCode.Powers;

public sealed class MapBountyPower : InstancedPippiPower
{
    private Node2D? _tag;

    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("Pp", 80)];
    internal int RewardPp
    {
        get => DynamicVars["Pp"].IntValue;
        set => DynamicVars["Pp"].BaseValue = value;
    }

    public override Task AfterApplied(Creature? applier, CardModel? cardSource)
    {
        _tag = PippiTargetMark.Attach(Owner, TargetMark.Bounty, Amount);
        return Task.CompletedTask;
    }

    public override Task AfterRemoved(Creature oldOwner)
    {
        PippiTargetMark.Release(_tag);
        _tag = null;
        return Task.CompletedTask;
    }

    public override async Task AfterDeath(PlayerChoiceContext choiceContext, Creature creature, CardModel? source,
        bool wasRemovalPrevented, float deathAnimLength)
    {
        if (creature != Owner || wasRemovalPrevented || creature.IsAlive || Applier is null)
            return;
        PippiFight.For(Applier)?.AddCardPp(RewardPp);
        PippiAttackAccents.Show(Owner, AttackAccent.BountyPaid);
        await PowerCmd.Remove(this);
    }

    public override async Task BeforeSideTurnStart(PlayerChoiceContext choiceContext, CombatSide side,
        IReadOnlyList<Creature> participants, ICombatState combatState)
    {
        if (Applier is not { } marker || !participants.Contains(marker))
            return;
        await PowerCmd.Decrement(this);
        PippiTargetMark.Remaining(_tag, Amount);
    }
}
