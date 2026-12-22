using MegaCrit.Sts2.Core.Entities.Cards;

namespace Pippi.PippiCode.Cards;

public abstract class PippiModCard(int cost, CardType type, TargetType target)
    : PippiCard(cost, type, CardRarity.Rare, target)
{
    internal bool GeneratedByModForm { get; private set; }

    internal void ApplyModFormKeywords()
    {
        GeneratedByModForm = true;
        RemovePrintedExhaust();
        RemovePrintedKeyword(CardKeyword.Retain);
        RemovePrintedKeyword(BaseLib.Cards.BaseLibKeywords.Purge);
        AddKeyword(Delete);
        AddKeyword(CardKeyword.Ethereal);
    }
}
