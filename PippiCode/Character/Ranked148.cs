using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using Pippi.PippiCode.Cards;
using Pippi.PippiCode.Powers;

namespace Pippi.PippiCode.Character;

internal sealed partial class ChartRules
{
    // Clearing Combo counts as loss. It is not a purchase for Tuning.
    private async Task<int> EmptyCombo(CardPlay play)
    {
        var payments = PaymentsFor(play);
        if (play.IsFirstInSeries)
            payments.ComboCleared = await Fight.LoseCombo(Self, Fight.Combo);
        return payments.ComboCleared;
    }

    private IEnumerable<CardModel> StatusCards(bool includeCurses = false) =>
        CardPile.GetCards(player, PileType.Hand, PileType.Draw, PileType.Discard)
            .Where(c => c.Type == CardType.Status || (includeCurses && c.Type == CardType.Curse));

    private async Task ExhaustStatuses(PlayerChoiceContext ctx, int? randomLimit = null, bool includeCurses = false)
    {
        // Commit the entire choice before exhaustion can draw or recycle a card.
        var pool = StatusCards(includeCurses).ToList();
        var batch = new List<CardModel>();
        if (randomLimit is not int limit || pool.Count <= limit) batch = pool;
        else while (batch.Count < limit)
        {
            int index = player.RunState.Rng.CombatCardGeneration.NextInt(pool.Count);
            batch.Add(pool[index]);
            pool.RemoveAt(index);
        }
        foreach (var card in batch)
        {
            if (!Live) break;
            if (card.Pile?.Type is not (PileType.Hand or PileType.Draw or PileType.Discard)) continue;
            await CardCmd.Exhaust(ctx,card,skipVisuals:card.Pile.Type != PileType.Hand);
        }
    }

    private async Task EditHand()
    {
        var targets = Hand.Where(c => c.Type is CardType.Status or CardType.Curse).ToArray();
        if (targets.Length == 0) return;
        var pool = ModelDb.CardPool<PippiCardPool>().AllCards.OfType<BeatmapCard>()
            .Where(c => c.CanBeGeneratedInCombat && c.Rarity is CardRarity.Common or CardRarity.Uncommon or CardRarity.Rare)
            .OrderBy(c => c.Id.Entry, StringComparer.Ordinal).ToArray();
        if (pool.Length == 0) return;
        foreach (var original in targets)
        {
            if (!Live || original.Pile?.Type != PileType.Hand) continue;
            var next = Combat.CreateCard(pool[player.RunState.Rng.CombatCardGeneration.NextInt(pool.Length)],player);
            if (original.IsTransformable) await CardCmd.Transform(original,next);
            else
            {
                // Some curses protect their permanent deck copy. Only replace the combat copy.
                await CardPileCmd.RemoveFromCombat(original);
                await CardPileCmd.AddGeneratedCardToCombat(next,PileType.Hand,player);
            }
        }
    }
}
