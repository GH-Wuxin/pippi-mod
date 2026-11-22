using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;

namespace Pippi.PippiCode.Powers;

public sealed class AimLockPower : InstancedPippiPower
{
    public override PowerType Type => PowerType.Debuff;
    private CardModel? _attack;
    private CardModel? _applyingCard;

    public override Task AfterApplied(Creature? applier, CardModel? cardSource)
    {
        _applyingCard = cardSource;
        return Task.CompletedTask;
    }

    private bool Matches(Creature? dealer, Creature? target, ValueProp props, CardModel? card) =>
        target == Owner && dealer?.Side == Applier?.Side && card?.Type == CardType.Attack &&
        props.IsPoweredAttack() && card != _applyingCard && (_attack is null || _attack == card);

    public override decimal ModifyDamageAdditive(Creature? target, decimal amount, ValueProp props,
        Creature? dealer, CardModel? cardSource, CardPlay? cardPlay) =>
        Matches(dealer, target, props, cardSource) ? Amount : 0;

    public override Task AfterDamageGiven(PlayerChoiceContext choiceContext, Creature? dealer, DamageResult result,
        ValueProp props, Creature target, CardModel? cardSource)
    {
        if (Matches(dealer, target, props, cardSource))
            _attack = cardSource;
        return Task.CompletedTask;
    }

    public override Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (!cardPlay.IsLastInSeries)
            return Task.CompletedTask;
        if (_applyingCard == cardPlay.Card)
            _applyingCard = null;
        return cardPlay.Card == _attack ? PowerCmd.Remove(this) : Task.CompletedTask;
    }

    public override Task BeforeSideTurnStart(PlayerChoiceContext choiceContext, CombatSide side,
        IReadOnlyList<Creature> participants, ICombatState combatState) =>
        Applier is not null && participants.Contains(Applier) ? PowerCmd.Remove(this) : Task.CompletedTask;
}
