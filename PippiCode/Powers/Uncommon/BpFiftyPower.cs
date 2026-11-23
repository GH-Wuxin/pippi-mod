using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using Pippi.PippiCode.Character;

namespace Pippi.PippiCode.Powers;

public sealed class BpFiftyPower : InstancedPippiPower
{
    private int _remaining = 5;
    public override int DisplayAmount => _remaining;

    public override async Task AfterCardExhausted(PlayerChoiceContext choiceContext, CardModel card, bool causedByEthereal)
    {
        if (card.IsDupe || (PippiReplayScope.RepeatedCard is { } repeated && card != repeated) ||
            card.Owner.Creature.Side != Owner.Side || _remaining <= 0)
            return;
        _remaining--;
        PippiFight.For(Owner)?.AddCardPp(Amount);
        Flash();
        InvokeDisplayAmountChanged();
        if (_remaining == 0)
            await PowerCmd.Remove(this);
    }
}
