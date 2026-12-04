using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;

namespace Pippi.PippiCode.Powers;

// Keep the offset on one removable debuff. Native Strength and Dexterity can
// change independently, so cleansing or dying never grants a compensating buff.
public sealed class OopartPower : PippiPower
{
    public override PowerType Type => PowerType.Debuff;
    public override PowerStackType StackType => PowerStackType.Counter;

    internal static int Loss(bool light, int current) => light ? Math.Max(0, 3 - current) : current > 0 ? 1 : 7;

    public override decimal ModifyDamageAdditive(Creature? target, decimal amount, ValueProp props,
        Creature? dealer, CardModel? cardSource, CardPlay? cardPlay) =>
        dealer == Owner && props.IsPoweredAttack() ? -Amount : 0;

    public override decimal ModifyBlockAdditive(Creature target, decimal block, ValueProp props,
        CardModel? cardSource, CardPlay? cardPlay) =>
        (cardSource?.Owner.Creature ?? target) == Owner && props.IsPoweredCardOrMonsterMoveBlock() ? -Amount : 0;
}
