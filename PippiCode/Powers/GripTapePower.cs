using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;

namespace Pippi.PippiCode.Powers;

public sealed class GripTapePower : PippiPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Single;

    internal Task PreventComboLoss()
    {
        Flash();
        return PowerCmd.Remove(this);
    }

    // A teammate's extra turn doesn't end the owner's protection.
    public override Task BeforeSideTurnStart(PlayerChoiceContext context, CombatSide side,
        IReadOnlyList<Creature> participants, ICombatState combatState) =>
        side == CombatSide.Player && participants.Contains(Owner) && !Character.LightMode.For(Owner.Player)
            ? PowerCmd.Remove(this) : Task.CompletedTask;
}
