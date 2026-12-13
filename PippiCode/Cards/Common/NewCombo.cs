using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using Pippi.PippiCode.Character;
using Pippi.PippiCode.Powers;

namespace Pippi.PippiCode.Cards;

public sealed class NewCombo() : PippiCard(0, CardType.Skill, CardRarity.Common, TargetType.Self)
{
    protected override IEnumerable<CardKeyword> StandardKeywords => [CardKeyword.Exhaust];
    protected override IEnumerable<DynamicVar> StandardVars =>
        [new DynamicVar("Combo", 40), new DynamicVar("Bpm", 20)];
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.FromPower<ComboPower>(), HoverTipFactory.FromPower<BpmPower>()];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        if (CurrentCombo < 100)
            await GainBpm(context, DynamicVars["Bpm"].IntValue);
        await GainCombo(context, play, DynamicVars["Combo"].IntValue);
    }

    protected override void UpgradeStandard()
    {
        DynamicVars["Combo"].UpgradeValueBy(20);
        DynamicVars["Bpm"].UpgradeValueBy(10);
    }
}
