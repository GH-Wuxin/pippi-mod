using Pippi.PippiCode.Character;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;

namespace Pippi.PippiCode.Powers;

public sealed class BurstHitPower : TurnLimitedPippiPower
{
    internal int VisualRemaining => Math.Max(0, Amount - TriggersThisTurn);

    public override async Task AfterDamageGiven(PlayerChoiceContext context, Creature? dealer, DamageResult result,
        ValueProp props, Creature target, CardModel? cardSource)
    {
        if (dealer != Owner || target.Side == Owner.Side || cardSource?.Type != CardType.Attack ||
            result.TotalDamage <= 0 || !props.IsPoweredAttack() || TriggersThisTurn >= Amount ||
            Owner.GetPower<ComboPower>() is not { } combo)
            return;
        TriggersThisTurn++;
        Flash();
        await combo.GainCombo(context, LightMode.For(Owner.Player) ? 8 : 10, cardSource);
        PippiPowerDisplay.Signal(Owner, PowerStyle.Burst, hit: target);
    }
}
