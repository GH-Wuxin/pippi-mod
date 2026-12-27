using MegaCrit.Sts2.Core.Nodes.CommonUi;
using HarmonyLib;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Random;
using Pippi.PippiCode.Character;

namespace Pippi.PippiCode.Cards;

// Tagged as a beatmap but deliberately outside BeatmapCard. Random song
// generators draw from BeatmapCard, and must never generate a new assignment.
public sealed class Wip() : PippiCard(-1, CardType.Quest, CardRarity.Quest, TargetType.None)
{
    protected override IEnumerable<CardKeyword> StandardKeywords => [BeatmapCard.Beatmap, CardKeyword.Unplayable];
    public override bool CanBeGeneratedInCombat => false;
    public override bool CanBeGeneratedByModifiers => false;
    protected override Task OnPlay(PlayerChoiceContext context, CardPlay play) => Task.CompletedTask;
    protected override void UpgradeStandard() { }

    internal static List<CardModel> Songs(Player player, CardRarity? rarity = null) =>
        ModelDb.CardPool<PippiCardPool>().AllCards.Where(card => card is BeatmapCard &&
            (rarity == null || card.Rarity == rarity) &&
            card.Rarity is CardRarity.Common or CardRarity.Uncommon or CardRarity.Rare &&
            card.IsAllowedInRun(player.RunState)).OrderBy(c => c.Id.Entry, StringComparer.Ordinal).ToList();

    // Snapshot lazy deck selections before replacing a card in the same pile.
    [HarmonyPatch(typeof(CardCmd), nameof(CardCmd.Upgrade), typeof(IEnumerable<CardModel>), typeof(CardPreviewStyle))]
    private static class Snapshot
    {
        private static void Prefix(ref IEnumerable<CardModel> cards)
        {
            if (cards is not CardModel[]) cards = cards.ToArray();
        }
    }

    [HarmonyPatch(typeof(CardModel), nameof(FinalizeUpgradeInternal))]
    private static class Complete
    {
        private static void Postfix(CardModel __instance)
        {
            if (__instance is not Wip { IsUpgraded: true, Pile.Type: PileType.Deck } wip) return;
            var owner = wip.Owner;
            // Preview, inspect, and combat copies never advance the run's RNG.
            if (!owner.Deck.Cards.Contains(wip)) return;
            var song = owner.PlayerRng.Rewards.NextItem(Songs(owner));
            if (song != null)
                TaskHelper.RunSafely(CardCmd.Transform(wip, owner.RunState.CreateCard(song, owner)));
        }
    }
}
