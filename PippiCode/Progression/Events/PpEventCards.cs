using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Events;
using MegaCrit.Sts2.Core.Factories;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Cards;
using MegaCrit.Sts2.Core.Models.Enchantments;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using MegaCrit.Sts2.Core.Nodes.GodotExtensions;
using MegaCrit.Sts2.Core.Nodes.Vfx;

namespace Pippi.PippiCode.Progression;

internal sealed partial class PpEventPage
{
    private static CardSelectorPrefs Pick(LocString prompt, int count, bool cancel = true) =>
        new(prompt, count) { Cancelable = cancel, RequireManualConfirmation = true };

    private void RemoveCards(string key, int price, int count)
    {
        if (Owner.Deck.Cards.Count(c => c.IsRemovable) < count) return;
        Add(key, price, Nothing, true, prepare: async () =>
        {
            var selected = (await CardSelectCmd.FromDeckForRemoval(Owner, Pick(CardSelectorPrefs.RemoveSelectionPrompt, count))).ToList();
            return selected.Count == count ? () => CardPileCmd.RemoveFromDeck(selected) : null;
        });
    }

    private void TransformCards(string key, int price, int count, EventOption? origin = null)
    {
        if (Owner.Deck.Cards.Count(c => c.IsTransformable) < count) return;
        Add(key, price, Nothing, true, origin: origin, prepare: async () =>
        {
            var selected = (await CardSelectCmd.FromDeckForTransformation(Owner,
                Pick(CardSelectorPrefs.TransformSelectionPrompt, count, !(room.IsShared && InParty)))).ToList();
            if (selected.Count != count) return null;
            return async () =>
            {
                foreach (var card in selected)
                    await CardCmd.TransformToRandom(card, room.Rng, CardPreviewStyle.EventLayout);
            };
        });
    }

    private void Enchant<T>(string key, int price, int amount) where T : EnchantmentModel
    {
        var enchant = ModelDb.Enchantment<T>();
        if (!Owner.Deck.Cards.Any(enchant.CanEnchant))
        {
            if (enchant is SoulsPower && Owner.Deck.Cards.Any(PippiProtectedExhaust.IsProtected))
            {
                var locked = new EventOption(room, null, Text(room, key, "title", PpWallet.EventPrice(Owner, price)),
                    Common("PROTECTED_EXHAUST"), Prefix(room, key), []);
                offers.Add(new Offer(Owner, locked, null, () => Task.FromResult(false)));
            }
            return;
        }
        Add(key, price, Nothing, true, prepare: async () =>
        {
            var prompt = enchant is SoulsPower ? Common("PROTECTED_EXHAUST_SELECT") : CardSelectorPrefs.EnchantSelectionPrompt;
            var card = (await CardSelectCmd.FromDeckForEnchantment(Owner, enchant, amount,
                Pick(prompt, 1))).FirstOrDefault();
            // Selection is prepared before Pay() charges pp. Revalidate after the
            // network choice so an invalid enchantment is never billed.
            if (card == null || !enchant.CanEnchant(card)) return null;
            return () =>
            {
                if (!enchant.CanEnchant(card))
                    throw new InvalidOperationException("The selected enchantment is no longer valid.");
                CardCmd.Enchant<T>(card, amount);
                if (NCardEnchantVfx.Create(card) is { } effect) NRun.Instance?.GlobalUi.CardPreviewContainer.AddChildSafely(effect);
                return Task.CompletedTask;
            };
        });
    }

    private void UpgradeOne()
    {
        if (!Owner.Deck.Cards.Any(c => c.IsUpgradable)) return;
        Add("RELEASE", 120, Nothing, true, prepare: async () =>
        {
            var card = (await CardSelectCmd.FromDeckForUpgrade(Owner, Pick(CardSelectorPrefs.UpgradeSelectionPrompt, 1))).FirstOrDefault();
            if (card == null) return null;
            return () => { CardCmd.Upgrade(card, CardPreviewStyle.EventLayout); return Task.CompletedTask; };
        });
    }

    private void PreviewTransformation()
    {
        if (!Owner.Deck.Cards.Any(c => c.IsTransformable)) return;
        Add("PREVIEW", 80, Nothing, false, prepare: async () =>
        {
            var card = (await CardSelectCmd.FromDeckForTransformation(Owner, Pick(CardSelectorPrefs.TransformSelectionPrompt, 1))).FirstOrDefault();
            if (card == null) return null;
            return () =>
            {
                var replacement = CardFactory.CreateRandomCardForTransform(card, false, room.Rng);
                (string, object)[] vars = [("Original", card.Title), ("Replacement", replacement.Title)];
                var preview = Text(room, "PREVIEW", "result", 80, vars);
                EventOption Follow(string key, Func<Task> effect) =>
                    new(room, async () =>
                    {
                        if (visit.Busy || room.IsFinished || !ReferenceEquals(room.Description, preview)) return;
                        visit.Busy = true;
                        try { await effect(); Finish(room, Text(room, key, "result", 0, vars)); }
                        finally { visit.Busy = false; }
                    }, Text(room, key, "title", 0, vars), Text(room, key, "description", 0, vars), Prefix(room, key),
                    [MegaCrit.Sts2.Core.HoverTips.HoverTipFactory.FromCard(key == "ACCEPT" ? replacement : card)]);
                Navigate(preview,
                    [Follow("ACCEPT", () => CardCmd.Transform(card, replacement, CardPreviewStyle.EventLayout)), Follow("DECLINE", Nothing)]);
                return Task.CompletedTask;
            };
        });
    }

    private void ForgeBoth()
    {
        static bool Material(CardModel card, CardTag tag) =>
            card.Rarity == CardRarity.Basic && card.IsRemovable && card.Tags.Contains(tag);
        if (Owner.Deck.Cards.Count(c => Material(c, CardTag.Strike)) < 2 ||
            Owner.Deck.Cards.Count(c => Material(c, CardTag.Defend)) < 2) return;
        Add("BOTH", 300, Nothing, true, prepare: async () =>
        {
            var prefs = Pick(CardSelectorPrefs.RemoveSelectionPrompt, 2);
            var strikes = (await CardSelectCmd.FromDeckForRemoval(Owner, prefs, c => Material(c, CardTag.Strike))).ToList();
            if (strikes.Count != 2) return null;
            var defends = (await CardSelectCmd.FromDeckForRemoval(Owner, prefs, c => Material(c, CardTag.Defend) && !strikes.Contains(c))).ToList();
            if (defends.Count != 2) return null;
            return async () =>
            {
                await CardPileCmd.RemoveFromDeck([.. strikes, .. defends]);
                CardModel[] products = [Owner.RunState.CreateCard<UltimateStrike>(Owner), Owner.RunState.CreateCard<UltimateDefend>(Owner)];
                CardCmd.PreviewCardPileAdd(await CardPileCmd.Add(products, PileType.Deck), 1.2f, CardPreviewStyle.EventLayout);
            };
        });
    }

    private void ProtectReflections()
    {
        int count = Math.Min(2, Owner.Deck.Cards.Count(c => c.IsUpgraded));
        for (int i = 1; i <= count; i++)
        {
            int guarded = i;
            Reward(guarded == 1 ? "GUARD_ONE" : "GUARD_TWO", 120 * guarded, async () =>
            {
                var upgraded = Owner.Deck.Cards.Where(c => c.IsUpgraded).ToList();
                for (int j = guarded; j < Math.Min(2, count); j++)
                {
                    var card = room.Rng.NextItem(upgraded)!;
                    upgraded.Remove(card);
                    CardCmd.Downgrade(card);
                    CardCmd.Preview(card, 1.2f, CardPreviewStyle.MessyLayout);
                    await Cmd.CustomScaledWait(.3f, .5f);
                }
                var eligible = Owner.Deck.Cards.Where(c => c.IsUpgradable).ToList();
                for (int j = 0; j < 4 && eligible.Count > 0; j++)
                {
                    var card = room.Rng.NextItem(eligible)!;
                    eligible.Remove(card);
                    CardCmd.Upgrade(card, CardPreviewStyle.MessyLayout);
                    await Cmd.CustomScaledWait(.3f, .5f);
                }
            });
        }
    }
}
