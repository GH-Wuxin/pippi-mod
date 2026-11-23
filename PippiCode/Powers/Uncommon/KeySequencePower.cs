using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;

namespace Pippi.PippiCode.Powers;

public sealed class KeySequencePower : TurnLimitedPippiPower
{
    private int _step;
    private CardPlay? _pending;

    public override Task BeforeSideTurnStart(PlayerChoiceContext choiceContext, CombatSide side,
        IReadOnlyList<Creature> participants, ICombatState combatState)
    {
        if (participants.Contains(Owner))
        {
            _step = 0;
            _pending = null;
        }
        return base.BeforeSideTurnStart(choiceContext, side, participants, combatState);
    }

    public override Task BeforeCardPlayed(CardPlay cardPlay)
    {
        if (cardPlay.Player != Owner.Player || !PippiBalance.IsManual(cardPlay) ||
            !PippiBalance.FirstResolution(cardPlay) || TriggersThisTurn > 0 || !CommonCardBudget.IsBest(this))
            return Task.CompletedTask;
        if (_step == 2 && cardPlay.Card.Type == CardType.Attack)
        {
            TriggersThisTurn++;
            if (CommonCardBudget.TryUseTurn(Owner, "KeySequence", 1))
                _pending = cardPlay;
        }
        _step = cardPlay.Card.Type switch
        {
            CardType.Attack => 1,
            CardType.Skill when _step == 1 => 2,
            _ => 0
        };
        return Task.CompletedTask;
    }

    public override async Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (!ReferenceEquals(_pending, cardPlay))
            return;
        _pending = null;
        Flash();
        if (Owner.GetPower<ComboPower>() is { } combo)
            await combo.GainCombo(choiceContext, Amount, cardPlay.Card);
        await CardPileCmd.Draw(choiceContext, 1, cardPlay.Player);
    }
}
