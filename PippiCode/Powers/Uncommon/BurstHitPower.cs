using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;

namespace Pippi.PippiCode.Powers;

public sealed class BurstHitPower : TurnLimitedPippiPower
{
    public override async Task AfterDamageGiven(PlayerChoiceContext choiceContext, Creature? dealer, DamageResult result,
        ValueProp props, Creature target, CardModel? cardSource)
    {
        if (dealer != Owner || target.Side == Owner.Side || cardSource?.Type != CardType.Attack ||
            result.UnblockedDamage + result.BlockedDamage + result.OverkillDamage <= 0 ||
            !props.IsPoweredAttack() ||
            !CommonCardBudget.IsBest(this) || Owner.GetPower<ComboPower>() is not { } combo ||
            !CommonCardBudget.TryUseTurn(Owner, "Burst", Math.Min(12, Amount)))
            return;
        Flash();
        int comboPerHit = 15 * Owner.Powers.OfType<BurstHitPower>().Count();
        await combo.GainCombo(choiceContext, comboPerHit, cardSource);
    }
}
