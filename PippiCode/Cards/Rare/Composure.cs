using MegaCrit.Sts2.Core.Commands;
using Pippi.PippiCode.Powers;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using Pippi.PippiCode.Character;

namespace Pippi.PippiCode.Cards;

public sealed class Composure() : PippiCard(1, CardType.Power, CardRarity.Rare, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> StandardVars =>
        [new DynamicVar("Pp", 10)];

    protected override Task OnPlay(PlayerChoiceContext context, CardPlay play) =>
        Light ? Character.ChartRules.For(play.Player).Play(context, play) : PlayStandard(context, play);

    private Task PlayStandard(PlayerChoiceContext choiceContext, CardPlay cardPlay) =>
        PowerCmd.Apply<ComposePower>(choiceContext, Owner.Creature, DynamicVars["Pp"].BaseValue, Owner.Creature, this);

    protected override void UpgradeStandard() => DynamicVars["Pp"].UpgradeValueBy(5);
}
