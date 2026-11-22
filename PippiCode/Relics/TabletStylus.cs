using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.HoverTips;
using Pippi.PippiCode.Powers;

namespace Pippi.PippiCode.Relics;

public sealed class TabletStylus : PippiRelic
{
    public override RelicRarity Rarity => RelicRarity.Uncommon;

    internal const int MilestoneInterval = 25;
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromPower<BpmPower>()];
}
