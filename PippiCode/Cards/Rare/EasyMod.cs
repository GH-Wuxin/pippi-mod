using Pippi.PippiCode.Character;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using Pippi.PippiCode.Powers;

namespace Pippi.PippiCode.Cards;

public sealed class EasyMod() : PippiModCard(2, CardType.Power, TargetType.Self)
{
    protected override Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay) =>
        PippiBalance.FirstResolution(cardPlay) && PippiBalance.TryClaimOriginal(this, "EasyContinues")
            ? PowerCmd.Apply<EasyModPower>(choiceContext, Owner.Creature, 2, Owner.Creature, this)
            : Task.CompletedTask;

    protected override void OnUpgrade() => EnergyCost.UpgradeBy(-1);
}
