using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;

namespace Pippi.PippiCode.Powers;

public sealed class BurningHeartPower : TurnLimitedPippiPower
{
    public override async Task AfterCardExhausted(PlayerChoiceContext choiceContext, CardModel card, bool causedByEthereal)
    {
        if (card.Owner.Creature.Side != Owner.Side || TriggersThisTurn >= 2)
            return;
        TriggersThisTurn++;
        Flash();
        await PowerCmd.Apply<BpmPower>(choiceContext, Owner, Amount, Owner, card);
    }
}
