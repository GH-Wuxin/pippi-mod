using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using Pippi.PippiCode.Character;

namespace Pippi.PippiCode.Powers;

public sealed class DoubletapPower : InstancedPippiPower
{
    private CardModel? _manual;
    private int _replayIndex;

    public override Task AfterApplied(Creature? applier, CardModel? cardSource)
    {
        PippiSkillDisplay.SetDoubletap(Owner, true);
        return Task.CompletedTask;
    }

    public override Task AfterRemoved(Creature oldOwner)
    {
        PippiSkillDisplay.SetDoubletap(oldOwner, oldOwner.HasPower<DoubletapPower>());
        return Task.CompletedTask;
    }

    public override CardLocation ModifyCardPlayResultLocation(CardModel card, bool isAutoPlay, ResourceInfo resources, CardLocation cardLocation)
    {
        if (card.Owner == Owner.Player) _manual = !isAutoPlay && !card.IsDupe ? card : null;
        return cardLocation;
    }

    public override int ModifyCardPlayCount(CardModel card, Creature? target, int playCount)
    {
        if (card.Owner.Creature != Owner || card.Type != CardType.Attack ||
            (LightMode.For(Owner.Player) && card != _manual))
            return playCount;
        _replayIndex = playCount;
        return playCount + 1;
    }

    public override Task AfterModifyingCardPlayCount(CardModel card)
    {
        PippiSkillDisplay.QueueDoubletap(card, _replayIndex);
        return PowerCmd.Remove(this);
    }

    public override Task AfterSideTurnEnd(PlayerChoiceContext choiceContext, CombatSide side, IEnumerable<Creature> participants) =>
        participants.Contains(Owner) ? PowerCmd.Remove(this) : Task.CompletedTask;
}
