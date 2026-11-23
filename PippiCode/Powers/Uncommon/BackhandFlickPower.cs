using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;
using Pippi.PippiCode.Difficulty;

namespace Pippi.PippiCode.Powers;

public sealed class BackhandFlickPower : TurnLimitedPippiPower
{
    public override async Task AfterDamageReceived(PlayerChoiceContext choiceContext, Creature target, DamageResult result,
        ValueProp props, Creature? dealer, CardModel? cardSource)
    {
        if (target != Owner || Owner.CombatState?.CurrentSide != CombatSide.Enemy || dealer?.Side != CombatSide.Enemy ||
            !props.IsPoweredAttack() || !result.WasFullyBlocked || result.BlockedDamage <= 0 ||
            Owner.Player is not { } player || HiddenCombat.Remaining(player) == 0 ||
            !CommonCardBudget.IsBest(this) || !CommonCardBudget.TryUseTurn(Owner, "BackhandFlick", 1))
            return;
        var attack = PileType.Discard.GetPile(player).Cards.FirstOrDefault(card => card.Type == CardType.Attack);
        if (attack is null || (AutopilotModPower.IsAimedAttack(attack) && !dealer.IsHittable))
            return;
        Flash();
        await AutopilotModPower.PlayDirected(choiceContext, attack, dealer, continueFromLeft: false);
    }
}
