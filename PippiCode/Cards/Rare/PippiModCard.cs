using MegaCrit.Sts2.Core.Entities.Cards;

namespace Pippi.PippiCode.Cards;

public abstract class PippiModCard(int cost, CardType type, TargetType target)
    : PippiCard(cost, type, CardRarity.Rare, target)
{
    internal bool GeneratedByModForm { get; private set; }

    internal void ApplyModFormKeywords()
    {
        GeneratedByModForm = true;
        if (!Keywords.Contains(Delete)) AddKeyword(this is NoFailMod ? Delete : CardKeyword.Exhaust);
        AddKeyword(CardKeyword.Ethereal);
    }

    // Vanilla powers ordinarily go to None before checking the Exhaust keyword.
    protected override CardLocation GetResultLocationForCardPlay() =>
        GeneratedByModForm && !IsDupe && Type == CardType.Power && !Keywords.Contains(Delete)
            ? new CardLocation(Owner, PileType.Exhaust, CardPilePosition.Bottom)
            : base.GetResultLocationForCardPlay();
}
