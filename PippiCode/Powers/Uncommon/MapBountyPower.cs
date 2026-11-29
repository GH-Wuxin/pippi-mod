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
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("Pp", 80)];
    internal int RewardPp
    {
        get => DynamicVars["Pp"].IntValue;
        set => DynamicVars["Pp"].BaseValue = value;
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

    public override Task BeforeSideTurnStart(PlayerChoiceContext choiceContext, CombatSide side,
        IReadOnlyList<Creature> participants, ICombatState combatState) =>
        Applier is { } marker && participants.Contains(marker) ? PowerCmd.Decrement(this) : Task.CompletedTask;
}
