using Pippi.PippiCode.Character;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;

namespace Pippi.PippiCode.Powers;

public sealed class BurstHitPower : TurnLimitedPippiPower
{
    internal int VisualRemaining => LightMode.For(Owner.Player) ? Math.Max(0, Amount - TriggersThisTurn) : Amount;

    public override async Task AfterDamageGiven(PlayerChoiceContext context, Creature? dealer, DamageResult result,
        ValueProp props, Creature target, CardModel? cardSource)
    {
        if (dealer != Owner || target.Side == Owner.Side || cardSource?.Type != CardType.Attack ||
            result.TotalDamage <= 0 || !props.IsPoweredAttack() || LightMode.For(Owner.Player) && TriggersThisTurn >= Amount ||
            Owner.GetPower<ComboPower>() is not { } combo)
            return;
        if (LightMode.For(Owner.Player)) TriggersThisTurn++;
        Flash();
        await combo.GainCombo(context, LightMode.For(Owner.Player) ? 8 : Amount, cardSource);
        PippiPowerDisplay.Signal(Owner, PowerStyle.Burst, hit: target);
    }
}
