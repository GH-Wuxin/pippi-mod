using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;

namespace Pippi.PippiCode.Powers;

public abstract class TurnLimitedPippiPower : InstancedPippiPower
{
    protected int TriggersThisTurn { get; set; }

    public override Task BeforeSideTurnStart(PlayerChoiceContext choiceContext, CombatSide side,
        IReadOnlyList<Creature> participants, ICombatState combatState)
    {
        if (participants.Contains(Owner))
            TriggersThisTurn = 0;
        return Task.CompletedTask;
    }
}
