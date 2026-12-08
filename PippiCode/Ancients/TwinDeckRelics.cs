using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Map;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Cards;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using MegaCrit.Sts2.Core.Random;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Saves.Runs;
using MegaCrit.Sts2.Core.Entities.Relics;
using Pippi.PippiCode.Character;
using Pippi.PippiCode.Progression;
using PippiCharacter = Pippi.PippiCode.Character.Pippi;

namespace Pippi.PippiCode.Ancients;

public sealed class FourKey : TwinRelic
{
    public override bool HasUponPickupEffect => true;

    private static IEnumerable<CardModel> Candidates(Player player)
    {
        bool light = LightMode.For(player);
        return GiftCards(player, CardType.Attack)
            .Where(card => (!light || card.Rarity == CardRarity.Common) && card.IsUpgradable);
    }

    public override bool IsAllowedAtNeow(Player player) =>
        base.IsAllowedAtNeow(player) && Candidates(player).Count() >= 4;

    public override async Task AfterObtained()
    {
        var offers = RollCards(new Rng(Owner, Id), Candidates(Owner), 4);
        foreach (var card in offers)
        {
            CardCmd.Upgrade(card, CardPreviewStyle.None);
            if (Light)
                TwinDeckMarks.MakeInnate(card);
        }

        var selected = (await CardSelectCmd.FromSimpleGrid(new BlockingPlayerChoiceContext(), offers, Owner,
            Light ? Choose(1, 1) : Choose(0, 2))).ToHashSet(ReferenceEqualityComparer.Instance);
        var chosen = offers.Where(selected.Contains).ToArray();
        foreach (var card in offers.Where(c => !selected.Contains(c))) Owner.RunState.RemoveCard(card);
        if (chosen.Length > 0) await DeckPreview.Add(chosen);
    }
}

public sealed class Rice : TwinRelic
{
    public override bool HasUponPickupEffect => true;

    private static IEnumerable<CardModel> Candidates(Player player)
    {
        var rarity = LightMode.For(player) ? CardRarity.Uncommon : CardRarity.Rare;
        return GiftCards(player, CardType.Attack).Where(card => card.Rarity == rarity);
    }

    public override bool IsAllowedAtNeow(Player player)
    {
        int count = LightMode.For(player) ? 1 : 2;
        return base.IsAllowedAtNeow(player) &&
            player.Deck.Cards.Count(card => IsBasic(card, CardTag.Strike) && card.IsRemovable) >= count &&
            Candidates(player).Count() >= count;
    }

    public override async Task AfterObtained()
    {
        int count = Light ? 1 : 2;
        var strikes = Owner.Deck.Cards.Where(card => IsBasic(card, CardTag.Strike) && card.IsRemovable).Take(count).ToArray();
        var attacks = RollCards(new Rng(Owner, Id), Candidates(Owner), strikes.Length);
        if (Light && strikes.Length == 1 && attacks.Count == 1)
        {
            await CardCmd.Transform(strikes[0], attacks[0], CardPreviewStyle.EventLayout);
            return;
        }

        await CardPileCmd.RemoveFromDeck(strikes.Take(attacks.Count).ToArray());
        await DeckPreview.Add(attacks);
    }
}

public sealed class LongNote : TwinRelic
{
    private bool _used;

    public override bool HasUponPickupEffect => true;
    public override bool ShowCounter => IsMutable && Light && !Used;
    public override int DisplayAmount => Used ? 0 : 1;
    public override bool IsUsedUp => IsMutable && Light && Used;

    [SavedProperty]
    public bool Used
    {
        get => _used;
        set
        {
            AssertMutable();
            _used = value;
            Status = value ? RelicStatus.Disabled : RelicStatus.Normal;
            InvokeDisplayAmountChanged();
        }
    }

    protected override bool IsAllowedInternal(IRunState runState) =>
        !LightMode.Active(runState) || runState.Players.Count == 1;

    private static IEnumerable<CardModel> Candidates(Player player) =>
        GiftCards(player, CardType.Skill)
            .Where(card => card.Rarity is CardRarity.Uncommon or CardRarity.Rare && !card.EnergyCost.CostsX);

    public override bool IsAllowedAtNeow(Player player) =>
        base.IsAllowedAtNeow(player) && (LightMode.For(player) || Candidates(player).Any());

    public override async Task AfterObtained()
    {
        if (Light)
        {
            await PlayerCmd.GainGold(100, Owner);
            return;
        }

        var skill = RollCards(new Rng(Owner, Id), Candidates(Owner), 1).SingleOrDefault();
        if (skill is null) return;
        TwinDeckMarks.MakeFree(skill);
        await DeckPreview.Add(skill);
    }

    public override bool ShouldAllowFreeTravel() => Light && !Used && Owner.RunState.Players.Count == 1;

    public override Task AfterRoomEntered(AbstractRoom room)
    {
        if (ShouldAllowFreeTravel() && Owner.RunState is RunState run && run.CurrentRoomCount <= 1 &&
            run.VisitedMapCoords.Count >= 2 && run.Map.GetPoint(run.VisitedMapCoords[^2]) is { } previous &&
            run.CurrentMapPoint is { } current && !previous.Children.Contains(current))
        {
            Used = true;
        }
        return Task.CompletedTask;
    }
}

public sealed class PracticeTicket : TwinRelic
{
    public override bool HasUponPickupEffect => true;

    private static bool CanUpgrade(CardModel card) => IsBasic(card, CardTag.Defend) && card.IsUpgradable;

    public override bool IsAllowedAtNeow(Player player) =>
        base.IsAllowedAtNeow(player) && (player.Character is PippiCharacter || player.Deck.Cards.Any(CanUpgrade));

    public override Task AfterObtained()
    {
        if (Owner.Character is PippiCharacter)
            PpWallet.Grant(Owner, Light ? 120 : 300);
        var defends = Owner.Deck.Cards.Where(CanUpgrade).Take(Light ? 1 : 2);
        CardCmd.Upgrade(defends, CardPreviewStyle.EventLayout);
        return Task.CompletedTask;
    }
}

public sealed class MissingKeys : TwinRelic
{
    public override bool HasUponPickupEffect => true;

    public override bool IsAllowedAtNeow(Player player)
    {
        if (!base.IsAllowedAtNeow(player)) return false;
        if (LightMode.For(player)) return player.Creature.CurrentHp > 12;
        return player.Creature.MaxHp > 31 && GiftCards(player, CardType.Attack).Count() >= 3 &&
            GiftCards(player, CardType.Skill).Count() >= 3;
    }

    public override async Task AfterObtained()
    {
        var basics = Owner.Deck.Cards.Where(card => card.IsRemovable &&
            (IsBasic(card, CardTag.Strike) || IsBasic(card, CardTag.Defend))).ToArray();
        if (Light)
        {
            await LoseHp(12);
            var strikes = basics.FirstOrDefault(card => card.Tags.Contains(CardTag.Strike));
            var defend = basics.FirstOrDefault(card => card.Tags.Contains(CardTag.Defend));
            await CardPileCmd.RemoveFromDeck(new[] { strikes, defend }.OfType<MegaCrit.Sts2.Core.Models.CardModel>().Distinct().ToArray());
            return;
        }

        await CreatureCmd.LoseMaxHp(new ThrowingPlayerChoiceContext(), Owner.Creature, 31, null);
        await CardPileCmd.RemoveFromDeck(basics);
        var rng = new Rng(Owner, Id);
        var additions = RollCards(rng, GiftCards(Owner, CardType.Attack), 3);
        additions.AddRange(RollCards(rng, GiftCards(Owner, CardType.Skill), 3));
        await DeckPreview.Add(additions);
    }
}
