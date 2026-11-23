using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using Pippi.PippiCode.Powers;
using Pippi.PippiCode.Character;

namespace Pippi.PippiCode.Cards;

public sealed class ModForm() : PippiCard(2, CardType.Power, CardRarity.Rare, TargetType.Self)
{
    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (!PippiBalance.FirstResolution(cardPlay))
            return;
        var power = await PowerCmd.Apply<ModFormPower>(choiceContext, Owner.Creature, IsUpgraded ? 2 : 1, Owner.Creature, this);
        if (power is not null)
            await power.ChooseMod(choiceContext);
    }
}
