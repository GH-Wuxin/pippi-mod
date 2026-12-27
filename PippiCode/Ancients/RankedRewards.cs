using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Random;
using Pippi.PippiCode.Progression;

namespace Pippi.PippiCode.Ancients;

public sealed partial class BigNote
{
    public override bool HasUponPickupEffect => Revised;

    private static IEnumerable<CardModel> Foreign(Player player) => ModelDb.AllCharacters
        .Where(ch => ch.Id != player.Character.Id)
        .SelectMany(ch => ch.CardPool.GetUnlockedCards(player.UnlockState, player.RunState.CardMultiplayerConstraint))
        .Where(c => c.Rarity == CardRarity.Rare && c.Type == CardType.Attack && c.IsAllowedInRun(player.RunState))
        .DistinctBy(c => c.Id).OrderBy(c => c.Id.Entry, StringComparer.Ordinal);

    internal override bool CanOffer(Player player) => !LightHandLimit.Enabled(player) || Foreign(player).Take(3).Count() == 3;

    public override async Task AfterObtained()
    {
        if (!Revised) return;
        var offers = RankedGifts.Draw(Foreign(Owner), new Rng(Owner, Id), 3)
            .Select(c => Owner.RunState.CreateCard(c, Owner)).ToArray();
        foreach (var card in offers) TwinDeckMarks.AddReplay(card);
        var chosen = (await CardSelectCmd.FromSimpleGrid(new BlockingPlayerChoiceContext(), offers, Owner,
            new CardSelectorPrefs(SelectionScreenPrompt, 1))).SingleOrDefault();
        foreach (var card in offers.Where(c => c != chosen)) Owner.RunState.RemoveCard(card);
        if (chosen != null) await DeckPreview.Add(chosen);
    }
}

public sealed class UraChart : MochaRelic
{
    private static readonly CardRarity[] Tiers = [CardRarity.Common, CardRarity.Uncommon, CardRarity.Rare];

    internal override bool CanOffer(Player player) => LightHandLimit.Enabled(player) &&
        player.Deck.Cards.Any(c => Tiers.Contains(c.Rarity) && RankedGifts.Chart(c));

    public override Task BeforeCombatStartLate()
    {
        if (!Revised || IsMelted) return Task.CompletedTask;
        var deck = CardPile.GetCards(Owner, PileType.Draw, PileType.Hand).Where(RankedGifts.Chart).ToArray();
        foreach (var rarity in Tiers)
        {
            var tier = deck.Where(c => c.Rarity == rarity).ToArray();
            if (tier.Length > 0) Owner.RunState.Rng.CombatCardGeneration.NextItem(tier)!.BaseReplayCount++;
        }
        if (deck.Length > 0) Flash();
        return Task.CompletedTask;
    }
}
