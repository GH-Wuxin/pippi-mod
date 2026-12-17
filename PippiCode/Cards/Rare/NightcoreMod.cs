using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using Pippi.PippiCode.Character;
using Pippi.PippiCode.Powers;

namespace Pippi.PippiCode.Cards;

public sealed class NightcoreMod() : PippiModCard(3, CardType.Skill, TargetType.Self)
{
    protected override IEnumerable<CardKeyword> StandardKeywords => [CardKeyword.Exhaust];
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromPower<BpmPower>()];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        await GainBpm(context, Light ? 180 : 300);
        PippiPowerDisplay.Signal(Owner.Creature, PowerStyle.Nightcore);
    }

    protected override void UpgradeStandard()
    {
        if (!GeneratedByModForm) RemovePrintedExhaust();
    }
}
