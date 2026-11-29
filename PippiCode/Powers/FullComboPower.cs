using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;
using Pippi.PippiCode.Character;

namespace Pippi.PippiCode.Powers;

public sealed class FullComboPower : PippiPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Single;
    public override string CustomPackedIconPath => $"{MainFile.ResPath}/images/ui/full_combo.tres";
    public override string CustomBigIconPath => CustomPackedIconPath;

    public override decimal ModifyDamageMultiplicative(Creature? target, decimal amount, ValueProp props,
        Creature? dealer, CardModel? cardSource, CardPlay? cardPlay) =>
        dealer == Owner && (target is null || target.Side != Owner.Side) &&
        PippiFight.For(Owner)?.FullComboUnlocked == true && !LightMode.For(Owner.Player) ? 3m : 1m;

    public override decimal ModifyMaxEnergy(Player player, decimal energy) =>
        player == Owner.Player && PippiFight.For(Owner)?.FullComboUnlocked == true ? energy + (LightMode.For(player) ? 1 : 2) : energy;
}
