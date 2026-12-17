using BaseLib.Patches.Content;
using MegaCrit.Sts2.Core.Entities.Cards;

namespace Pippi.PippiCode.Cards;

public abstract partial class PippiCard
{
    [CustomEnum, KeywordProperties(AutoKeywordPosition.After)]
    public static CardKeyword Delete;

    [CustomEnum, KeywordProperties(AutoKeywordPosition.After)]
    public static CardKeyword Unupgradable;

    protected override CardLocation GetResultLocationForCardPlay()
    {
        var result = base.GetResultLocationForCardPlay();
        return !IsDupe && Keywords.Contains(Delete)
            ? new CardLocation(Owner, Light ? PileType.None : PileType.Exhaust, CardPilePosition.Bottom)
            : result;
    }
}
