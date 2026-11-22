using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using Pippi.PippiCode.Powers;

namespace Pippi.PippiCode.Cards;

public sealed class GalaxyCollapse() : BeatmapCard(0, CardType.Skill, CardRarity.Rare, TargetType.Self)
{
    protected override IEnumerable<CardKeyword> AdditionalKeywords => [CardKeyword.Exhaust];

    protected override async Task PlayBeatmap(PlayerChoiceContext context, CardPlay play)
    {
        await PowerCmd.Apply<GalaxyCollapsePower>(context, Owner.Creature, 5, Owner.Creature, this);
        await CardPileCmd.Draw(context, 10m, Owner);
        await PlayerCmd.GainEnergy(4, Owner);
    }

    protected override void OnUpgrade() => AddKeyword(CardKeyword.Innate);
}
