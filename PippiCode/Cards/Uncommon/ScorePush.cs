using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using Pippi.PippiCode.Character;
using Pippi.PippiCode.Powers;

namespace Pippi.PippiCode.Cards;

public sealed class ScorePush() : PippiCard(0, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    protected override IEnumerable<CardKeyword> StandardKeywords => [CardKeyword.Retain, CardKeyword.Exhaust];
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.FromPower<ComboPower>(), HoverTipFactory.FromPower<BpmPower>()];
    protected override bool IsPlayable => CombatState is null || CurrentCombo >= 50;
    public override bool ShouldPlay(CardModel card, AutoPlayType autoPlayType) => card != this || IsPlayable;
    protected override IEnumerable<DynamicVar> StandardVars =>
        [new DynamicVar("Bpm", 100)];

    protected override Task OnPlay(PlayerChoiceContext context, CardPlay play) =>
        Light ? ChartRules.For(play.Player).Play(context, play) : PlayStandard(context, play);

    private async Task PlayStandard(PlayerChoiceContext context, CardPlay play)
    {
        if (await ChartRules.For(Owner).SpendCombo(context, 50, play))
            await GainBpm(context, DynamicVars["Bpm"].IntValue);
    }

    protected override void UpgradeStandard() => DynamicVars["Bpm"].UpgradeValueBy(50);
}
