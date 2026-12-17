using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using Pippi.PippiCode.Character;

namespace Pippi.PippiCode.Cards;

public sealed class PenLift() : PippiCard(0, CardType.Skill, CardRarity.Common, TargetType.Self)
{
    public override bool GainsBlock => true;
    protected override IEnumerable<CardKeyword> StandardKeywords => [CardKeyword.Exhaust];
    protected override IEnumerable<DynamicVar> StandardVars =>
        [new GrowthBlockVar(11, halfGrowth: true)];

    protected override Task OnPlay(PlayerChoiceContext context, CardPlay play) =>
        Light ? Character.ChartRules.For(play.Player).Play(context, play) : PlayStandard(context, play);

    private Task PlayStandard(PlayerChoiceContext context, CardPlay play) =>
        PippiBalance.GainGrowthBlock(context, play, DynamicVars.Block.BaseValue, halfGrowth: true);

    protected override void UpgradeStandard() => DynamicVars.Block.UpgradeValueBy(5);
}
