using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;

namespace Pippi.PippiCode.Cards;

public sealed class SaveMe() : BeatmapCard(0, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    protected override IEnumerable<CardKeyword> AdditionalKeywords => [CardKeyword.Retain];
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("Gain", 1)];

    protected override async Task PlayBeatmap(PlayerChoiceContext context, CardPlay play)
    {
        int gain = DynamicVars["Gain"].IntValue;
        await GainBpm(context, gain);
        await GainCombo(context, play, gain);
    }

    protected override CardLocation GetResultLocationForCardPlay()
    {
        var location = base.GetResultLocationForCardPlay();
        return location.pileType == PileType.Discard
            ? new CardLocation(Owner, PileType.Hand, CardPilePosition.Bottom) : location;
    }

    protected override void OnUpgrade() => DynamicVars["Gain"].UpgradeValueBy(1);
}
