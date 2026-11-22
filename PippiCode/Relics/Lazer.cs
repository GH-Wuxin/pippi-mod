using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.HoverTips;
using Pippi.PippiCode.Powers;

namespace Pippi.PippiCode.Relics;

public sealed class Lazer : PippiRelic
{
    public override RelicRarity Rarity => RelicRarity.Rare;
    public override Task AfterObtained() => Peppy.Fuse(Owner);

    internal const int ComboLoss = 20;
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromPower<ComboPower>()];
}
