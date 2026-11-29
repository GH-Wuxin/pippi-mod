using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models.Powers;
using Pippi.PippiCode.Powers;
using Pippi.PippiCode.Character;

namespace Pippi.PippiCode.Cards;

public sealed class TheUnforgiving() : BeatmapCard(2, CardType.Skill, CardRarity.Rare, TargetType.Self)
{
    protected override IEnumerable<CardKeyword> AdditionalKeywords => [CardKeyword.Retain, CardKeyword.Exhaust];
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromPower<BufferPower>()];

    protected override async Task PlayBeatmap(PlayerChoiceContext context, CardPlay play)
    {
        await BeatmapBuffer.Grant(context, this);
        if (play.IsFirstInSeries)
            PlayerCmd.EndTurn(Owner, canBackOut: false);
    }

    protected override void UpgradeStandard() => EnergyCost.UpgradeBy(-1);
}
