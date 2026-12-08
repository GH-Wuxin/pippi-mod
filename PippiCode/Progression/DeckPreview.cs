using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.CommonUi;

namespace Pippi.PippiCode.Progression;

internal static class DeckPreview
{
    internal static Task Add(CardModel card) => Add([card]);

    internal static async Task Add(IEnumerable<CardModel> cards)
    {
        var added = await CardPileCmd.Add(cards, PileType.Deck);
        Show(added);
    }

    internal static void Show(IReadOnlyList<CardPileAddResult> added) =>
        CardCmd.PreviewCardPileAdd(added, added.Count > 5 ? 2f : 1.2f,
            added.Count > 5 ? CardPreviewStyle.GridLayout : CardPreviewStyle.EventLayout);
}
