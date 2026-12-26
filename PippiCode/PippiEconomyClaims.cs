using BaseLib.Utils;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models;

namespace Pippi.PippiCode;

/// <summary>
/// Permanent rewards follow the original deck card. Fresh combat generation (for example,
/// Creative AI using Pippi's pool) shares one economic claim per card type/reward/combat,
/// so creating new object identities cannot farm permanent value by extending a safe fight.
/// This gate never suppresses a card's damage, Block, draw, or other combat effects.
/// </summary>
public static class PippiEconomyClaims
{
    private static readonly SpireField<PlayerCombatState, HashSet<(Type CardType, string Reward)>> GeneratedClaims =
        new(() => []);

    public static bool HasPersistentDeckSource(CardModel card)
    {
        var pending = new Stack<CardModel>();
        var seen = new HashSet<CardModel>(ReferenceEqualityComparer.Instance);
        pending.Push(card);
        while (pending.TryPop(out var current))
        {
            if (!seen.Add(current))
                continue;
            // A combat version retains DeckVersion even if Purge subsequently removes that deck card.
            if (current.DeckVersion is not null)
                return true;
            if (!current.IsCanonical && current.Owner?.Deck.Cards.Any(c => ReferenceEquals(c, current)) == true)
                return true;
            if (current.CloneOf is { } clone)
                pending.Push(clone);
        }
        return false;
    }

    // Only a pending reward explicitly canceled by Rewind can be claimed again.
    internal static void CancelPending(CardModel card, string rewardKey)
    {
        if (HasPersistentDeckSource(card))
            PippiBalance.For(card.Owner)?.OriginalClaims.Remove((PippiBalance.OriginalCard(card), rewardKey));
        else if (card.Owner.PlayerCombatState is { } combat)
            GeneratedClaims[combat]!.Remove((card.GetType(), rewardKey));
    }

    public static bool TryClaim(CardModel card, string rewardKey)
    {
        if (card.IsCanonical || card.IsDupe || card.Owner?.PlayerCombatState is not { } combat)
            return false;
        return HasPersistentDeckSource(card)
            ? PippiBalance.TryClaimOriginal(card, rewardKey)
            : GeneratedClaims[combat]!.Add((card.GetType(), rewardKey));
    }
}
