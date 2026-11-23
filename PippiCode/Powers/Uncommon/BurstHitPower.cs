using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;

namespace Pippi.PippiCode.Powers;

public sealed class BurstHitPower : TurnLimitedPippiPower
{
    private CardModel? _resolvingCard;
    private bool _firstResolution;

    public override Task BeforeCardPlayed(CardPlay cardPlay)
    {
        if (cardPlay.Player == Owner.Player)
        {
            _resolvingCard = cardPlay.Card;
            _firstResolution = PippiBalance.FirstResolution(cardPlay);
        }
        return Task.CompletedTask;
    }

    public override async Task AfterDamageGiven(PlayerChoiceContext choiceContext, Creature? dealer, DamageResult result,
        ValueProp props, Creature target, CardModel? cardSource)
    {
        if (dealer != Owner || target.Side == Owner.Side || cardSource?.Type != CardType.Attack ||
            result.UnblockedDamage + result.BlockedDamage + result.OverkillDamage <= 0 ||
            !props.IsPoweredAttack() || cardSource != _resolvingCard || !_firstResolution ||
            !CommonCardBudget.IsBest(this) || Owner.GetPower<ComboPower>() is not { } combo ||
            !CommonCardBudget.TryUseTurn(Owner, "Burst", Math.Min(12, Amount)))
            return;
        Flash();
        await combo.GainCombo(choiceContext, 15, cardSource);
    }
}
