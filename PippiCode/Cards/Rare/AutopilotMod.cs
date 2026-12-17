using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using Pippi.PippiCode.Powers;
using Pippi.PippiCode.Character;

namespace Pippi.PippiCode.Cards;

public sealed class AutopilotMod() : PippiModCard(1, CardType.Power, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> StandardVars => [new DynamicVar("Bonus", 8)];

    protected override Task OnPlay(PlayerChoiceContext context, CardPlay play) =>
        Light ? Character.ChartRules.For(play.Player).Play(context, play) : PlayStandard(context, play);

    private Task PlayStandard(PlayerChoiceContext choiceContext, CardPlay cardPlay) =>
        PowerCmd.Apply<AutopilotModPower>(choiceContext, Owner.Creature, DynamicVars["Bonus"].IntValue, Owner.Creature, this);

    protected override void UpgradeStandard() => DynamicVars["Bonus"].UpgradeValueBy(4);
}
