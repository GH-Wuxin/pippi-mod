using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.Models;

namespace Pippi.PippiCode.Powers;

public sealed class SuddenDeathModPower : RareBuff
{
    public override PowerStackType StackType => PowerStackType.Single;
    private CardModel? _manualAttack;

    public override CardLocation ModifyCardPlayResultLocation(CardModel card, bool isAutoPlay, ResourceInfo resources, CardLocation cardLocation)
    {
        if (card.Owner == Owner.Player)
            _manualAttack = !isAutoPlay && card.Type == CardType.Attack ? card : null;
        return cardLocation;
    }

    public override int ModifyCardPlayCount(CardModel card, Creature? target, int playCount) =>
        card == _manualAttack ? playCount + 1 : playCount;

    public override Task AfterCurrentHpChanged(Creature creature, decimal delta) =>
        creature == Owner && delta < 0 ? PowerCmd.Remove(this) : Task.CompletedTask;
}
