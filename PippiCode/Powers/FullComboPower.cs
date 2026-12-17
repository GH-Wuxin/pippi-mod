using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models.Powers;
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
        PippiFight.For(Owner)?.FullComboUnlocked == true
            ? !LightMode.For(Owner.Player) ? 3m
                : props.IsPoweredAttack() && (cardPlay?.Card ?? cardSource)?.Type == CardType.Attack ? 1.5m : 1m
            : 1m;

    public override async Task BeforeSideTurnStart(PlayerChoiceContext context, CombatSide side,
        IReadOnlyList<Creature> participants, ICombatState combatState)
    {
        if (side != CombatSide.Player || !participants.Contains(Owner) || !LightMode.For(Owner.Player)) return;
        Flash();
        await PowerCmd.Apply<StrengthPower>(context, Owner, 1, Owner, null);
    }

    public override decimal ModifyMaxEnergy(Player player, decimal energy) =>
        player == Owner.Player && !LightMode.For(player) && PippiFight.For(Owner)?.FullComboUnlocked == true
            ? energy + 2 : energy;
}
