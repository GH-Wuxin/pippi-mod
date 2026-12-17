using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using Pippi.PippiCode.Powers;
using Pippi.PippiCode.Character;

namespace Pippi.PippiCode.Cards;

public sealed class NumberOne() : PippiCard(1, CardType.Power, CardRarity.Rare, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> StandardVars =>
        [new DynamicVar("Combo", 20), new DynamicVar("InitialCombo", 50)];

    protected override Task OnPlay(PlayerChoiceContext context, CardPlay play) =>
        Light ? Character.ChartRules.For(play.Player).Play(context, play) : PlayStandard(context, play);

    private async Task PlayStandard(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await GainCombo(choiceContext, cardPlay, DynamicVars["InitialCombo"].IntValue);
        await PowerCmd.Apply<NumberOnePower>(choiceContext, Owner.Creature, DynamicVars["Combo"].BaseValue, Owner.Creature, this);
    }

    protected override void UpgradeStandard()
    {
        DynamicVars["Combo"].UpgradeValueBy(10);
        DynamicVars["InitialCombo"].UpgradeValueBy(30);
    }
}
