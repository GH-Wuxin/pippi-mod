using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.HoverTips;
using Pippi.PippiCode.Powers;

namespace Pippi.PippiCode.Relics;

public sealed class Headphones : PippiRelic
{
    public override RelicRarity Rarity => RelicRarity.Common;

    internal const int DrainReduction = 5;
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromPower<BpmPower>()];
}
