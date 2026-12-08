using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using Pippi.PippiCode.Character;

namespace Pippi.PippiCode.Powers;

public sealed class SeeYouNextTimePower : RareBuff
{
    public override async Task BeforeSideTurnStart(PlayerChoiceContext context, CombatSide side,
        IReadOnlyList<Creature> participants, ICombatState combatState)
    {
        if (side != CombatSide.Player || !participants.Contains(Owner) || Owner.IsDead) return;
        await CreatureCmd.Heal(Owner, Amount);
        PippiPowerDisplay.Signal(Owner, PowerStyle.SeeYouNextTime);
    }
}
