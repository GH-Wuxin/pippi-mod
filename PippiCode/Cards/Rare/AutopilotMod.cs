using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using Pippi.PippiCode.Powers;
using Pippi.PippiCode.Character;

namespace Pippi.PippiCode.Cards;

public sealed class AutopilotMod() : PippiModCard(1, CardType.Power, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("Bonus", 8)];

    protected override Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay) =>
        PippiBalance.FirstResolution(cardPlay)
            ? PowerCmd.Apply<AutopilotModPower>(choiceContext, Owner.Creature, DynamicVars["Bonus"].IntValue, Owner.Creature, this)
            : Task.CompletedTask;

    protected override void OnUpgrade() => DynamicVars["Bonus"].UpgradeValueBy(4);
}
