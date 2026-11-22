using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.ValueProps;

namespace Pippi.PippiCode.Powers;

public sealed class RestSliderPower : TurnLimitedPippiPower
{
    protected override string SmartDescriptionLocKey => Amount < 2 ? base.SmartDescriptionLocKey : Id.Entry + ".upgradedDescription";

    internal async Task OnPlayDrain(PlayerChoiceContext choiceContext, CardPlay cardPlay, int before, int after)
    {
        int crossed = (before >= 200 && after < 200 ? 1 : 0) | (before >= 300 && after < 300 ? 2 : 0);
        int unused = crossed & ~TriggersThisTurn;
        if (unused == 0 || (Amount == 1 && TriggersThisTurn != 0))
            return;
        TriggersThisTurn |= crossed;
        Flash();
        await CreatureCmd.GainBlock(Owner, 12, ValueProp.Unpowered, cardPlay);
        await CardPileCmd.Draw(choiceContext, 2, cardPlay.Player);
    }
}
