using Pippi.PippiCode.Character;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;

namespace Pippi.PippiCode.Powers;

public sealed class HalfTimeModPower : RareBuff
{
    public override Task AfterModifyingDamageAmount(CardModel? cardSource)
    {
        PippiPowerDisplay.Signal(Owner, PowerStyle.HalfTime);
        return Task.CompletedTask;
    }

    public override decimal ModifyDamageMultiplicativeLate(Creature? target, decimal amount, ValueProp props,
        Creature? dealer, CardModel? cardSource, CardPlay? cardPlay) =>
        target == Owner && amount > 0 && (!LightMode.For(Owner.Player) || dealer?.Side == MegaCrit.Sts2.Core.Combat.CombatSide.Enemy && props.IsPoweredAttack()) ? Math.Max(0, amount - Amount) / amount : 1;
}
