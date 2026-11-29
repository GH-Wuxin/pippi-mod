using Pippi.PippiCode.Character;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Models;

namespace Pippi.PippiCode.Powers;

public sealed class SuddenDeathModPower : RareBuff
{
    private CardModel? _manualAttack;
    private int _lastLightTurn = -1;

    public override CardLocation ModifyCardPlayResultLocation(CardModel card, bool isAutoPlay, ResourceInfo resources, CardLocation cardLocation)
    {
        if (card.Owner == Owner.Player)
            _manualAttack = !isAutoPlay && !card.IsDupe && card.Type == CardType.Attack &&
                (!LightMode.For(Owner.Player) || _lastLightTurn != Owner.Player!.PlayerCombatState!.TurnNumber) ? card : null;
        return cardLocation;
    }

    public override int ModifyCardPlayCount(CardModel card, Creature? target, int playCount) =>
        card == _manualAttack ? playCount + Amount : playCount;

    public override Task AfterModifyingCardPlayCount(CardModel card)
    {
        if (card == _manualAttack && LightMode.For(Owner.Player))
        {
            _lastLightTurn = Owner.Player!.PlayerCombatState!.TurnNumber;
            _manualAttack = null;
        }
        return Task.CompletedTask;
    }

    public override Task AfterCurrentHpChanged(Creature creature, decimal delta) =>
        creature == Owner && delta < 0 ? PowerCmd.Remove(this) : Task.CompletedTask;
}
