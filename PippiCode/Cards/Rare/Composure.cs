using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using Pippi.PippiCode.Character;

namespace Pippi.PippiCode.Cards;

public sealed class Composure() : PippiCard(1, CardType.Power, CardRarity.Rare, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> StandardVars =>
        [new DynamicVar("Bpm", 60), new DynamicVar("Combo", 100), new DynamicVar("Pp", 150)];

    protected override Task OnPlay(PlayerChoiceContext context, CardPlay play) =>
        Light ? Character.ChartRules.For(play.Player).Play(context, play) : PlayStandard(context, play);

    private async Task PlayStandard(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (PippiEconomyClaims.TryClaim(this, "Composure"))
            PippiFight.For(Owner.Creature)?.AddPowerPp(PowerStyle.Composure, DynamicVars["Pp"].IntValue);
        PippiPowerDisplay.Claim(Owner.Creature, PowerStyle.Composure);
        await GainBpm(choiceContext, DynamicVars["Bpm"].IntValue);
        await GainCombo(choiceContext, cardPlay, DynamicVars["Combo"].IntValue);
    }

    protected override void UpgradeStandard()
    {
        DynamicVars["Bpm"].UpgradeValueBy(20);
        DynamicVars["Pp"].UpgradeValueBy(50);
        DynamicVars["Combo"].UpgradeValueBy(40);
    }
}
