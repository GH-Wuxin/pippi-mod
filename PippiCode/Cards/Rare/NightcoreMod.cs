using Pippi.PippiCode.Character;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using Pippi.PippiCode.Powers;

namespace Pippi.PippiCode.Cards;

public sealed class NightcoreMod() : PippiModCard(2, CardType.Power, TargetType.Self)
{
    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (!PippiBalance.FirstResolution(cardPlay))
            return;
        await GainBpm(choiceContext, CurrentBpm / 2);
        await PowerCmd.Apply<NightcoreModPower>(choiceContext, Owner.Creature, 1, Owner.Creature, this);
    }

    protected override void OnUpgrade() => EnergyCost.UpgradeBy(-1);
}
