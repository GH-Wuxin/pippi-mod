using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models.Powers;
using Pippi.PippiCode.Character;

namespace Pippi.PippiCode.Cards;

public sealed class Tsukinami() : BeatmapCard(1, CardType.Skill, CardRarity.Rare, TargetType.Self)
{
    protected override IEnumerable<CardKeyword> AdditionalKeywords => [CardKeyword.Exhaust];
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromPower<RitualPower>()];

    protected override async Task PlayBeatmap(PlayerChoiceContext context, CardPlay play)
    {
        if (!PippiBalance.FirstResolution(play))
            return;
        await PowerCmd.Apply<StrengthPower>(context, Owner.Creature, 2, Owner.Creature, this);
        await PowerCmd.Apply<RitualPower>(context, Owner.Creature, 2, Owner.Creature, this);
    }

    protected override void OnUpgrade() => AddKeyword(CardKeyword.Innate);
}
