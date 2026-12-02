using Pippi.PippiCode.Character;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;

namespace Pippi.PippiCode.Powers;

public sealed class PenDefensePower : PippiPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;
    private int TriggerLimit => LightMode.For(Owner.Player) ? 1 : 3;
    internal int WearCount => 1 + Math.Max(0, TriggerLimit - CommonCardBudget.TurnUses(Owner, "PenDefense"));

    public override Task AfterDamageReceived(PlayerChoiceContext choiceContext, Creature target,
        DamageResult result, ValueProp props, Creature? dealer, CardModel? cardSource)
    {
        if (target != Owner || dealer?.Side != CombatSide.Enemy || !props.IsPoweredAttack() ||
            !result.WasFullyBlocked || result.BlockedDamage <= 0 ||
            !CommonCardBudget.TryUseTurn(Owner, "PenDefense", TriggerLimit))
            return Task.CompletedTask;

        PippiSkillDisplay.SetWear(Owner, SkillStyle.PenDefense, WearCount, reacted: true);
        return Owner.GetPower<ComboPower>()?.GainCombo(choiceContext, Amount, cardSource) ?? Task.CompletedTask;
    }

    public override Task BeforeSideTurnStart(PlayerChoiceContext choiceContext, CombatSide side,
        IReadOnlyList<Creature> participants, ICombatState combatState) =>
        side == Owner.Side ? PowerCmd.Remove(this) : Task.CompletedTask;
}
