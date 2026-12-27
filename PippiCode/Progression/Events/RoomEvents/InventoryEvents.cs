using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Gold;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.Events;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.RelicPools;
using MegaCrit.Sts2.Core.Random;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Saves.Runs;

namespace Pippi.PippiCode.Progression.Events;

internal static class RoomRelics
{
    internal static List<RelicModel> Available(Player player, RelicRarity rarity) =>
        ModelDb.RelicPool<SharedRelicPool>().GetUnlockedRelics(player.UnlockState)
            .Concat(player.Character.RelicPool.GetUnlockedRelics(player.UnlockState))
            .DistinctBy(r => r.Id)
            .Where(r => r.Rarity == rarity && r.IsAllowed(player.RunState) &&
                (r.IsStackable || player.Relics.All(owned => owned.Id != r.Id)) &&
                (!player.RelicGrabBag.IsPopulated || player.RelicGrabBag.Contains(r)))
            .OrderBy(r => r.Id.Entry, StringComparer.Ordinal).ToList();

    internal static RelicModel[] Roll(Player player, Rng rng, RelicRarity rarity, int count,
        Func<RelicModel, bool>? filter = null)
    {
        var choices = Available(player, rarity);
        if (filter != null)
            choices.RemoveAll(r => !filter(r));
        var selected = new List<RelicModel>();
        while (selected.Count < count && choices.Count > 0)
        {
            int index = rng.NextInt(choices.Count);
            selected.Add(choices[index]);
            choices.RemoveAt(index);
        }
        return selected.ToArray();
    }
}

public sealed class RecycleCards() : RoomEvent("RECYCLE", 0)
{
    protected override bool HasRankedIntro => true;
    public override bool IsAllowed(IRunState runState) => base.IsAllowed(runState) &&
        runState.Players.Any(p => p.Deck.Cards.Any(c => c.IsRemovable) && RoomEventProgress.Get(p).StoredCards.Count == 0);

    protected override IReadOnlyList<EventOption> GenerateInitialOptions() =>
        Player.Deck.Cards.Any(c => c.IsRemovable) && RoomEventProgress.Get(Player).StoredCards.Count == 0
            ? [Choice("STORE", StoreCards, tips: WithRules()),
                Choice($"TRASH_{Mode}", Trash, Text($"TRASH_RULE.{Mode}")), Leave()]
            : [Leave()];

    private async Task StoreCards()
    {
        var cards = (await CardSelectCmd.FromDeckForRemoval(Player, Select(Text("BUTTON.STORE"), 0, 4)))
            .ToArray();
        if (cards.Length == 0)
        {
            Show("INTRO", GenerateInitialOptions());
            return;
        }
        var save = RoomEventProgress.Get(Player);
        foreach (var card in cards)
        {
            if (!Light) EventCardMarks.ClearAuto(card);
            save.StoredCards.Add(card.ToSerializable());
            Player.Deck.RemoveInternal(card);
            Player.RunState.RemoveCard(card);
        }
        save.StorageBattles = Light ? 2 : 0;
        save.StorageAct = Light ? -1 : Player.RunState.CurrentActIndex;
        RoomEventProgress.Store(Player);
        if (Light) await RelicCmd.Obtain(ModelDb.Relic<StorageBox>().ToMutable(), Player);
        Finish($"{Mode}_STORE");
    }

    private async Task Trash()
    {
        var cards = (await CardSelectCmd.FromDeckForRemoval(Player,
            Select(CardSelectorPrefs.RemoveSelectionPrompt, 0, Light ? 1 : 3))).ToArray();
        if (cards.Length == 0)
        {
            Show("INTRO", GenerateInitialOptions());
            return;
        }
        await CardPileCmd.RemoveFromDeck(cards);
        Finish(Light ? "SHRED" : "TRASH");
    }

    internal static void BeforeRoom(Player player)
    {
        var save = RoomEventProgress.Get(player);
        if (save.StorageAct >= 0 && player.RunState.CurrentActIndex > save.StorageAct)
            ReturnCards(player);
    }

    internal static void AfterBattle(Player player, CombatRoom room)
    {
        var save = RoomEventProgress.Get(player);
        var run = player.RunState;
        bool actCompleted = save.StorageAct == run.CurrentActIndex && room.RoomType == RoomType.Boss &&
            run.CurrentMapCoord == (run.Map.SecondBossMapPoint ?? run.Map.BossMapPoint).coord;
        if (actCompleted || save.StorageBattles > 0 && --save.StorageBattles == 0)
            ReturnCards(player);
    }

    private static void ReturnCards(Player player)
    {
        var save = RoomEventProgress.Get(player);
        var snapshot = save.StoredCards.ToArray();
        save.StoredCards.Clear();
        save.StorageAct = -1;
        save.StorageBattles = 0;
        foreach (var entry in snapshot)
            if (player.RunState is RunState run)
                player.Deck.AddInternal(run.LoadCard(entry, player));
        RoomEventProgress.Store(player);
    }

    internal static async Task BorrowForCombat(CombatState combat, Player player, PlayerChoiceContext context)
    {
        var save = RoomEventProgress.Get(player);
        if (save.StorageAct != player.RunState.CurrentActIndex || save.StoredCards.Count == 0 ||
            CombatManager.Instance.IsOverOrEnding || player.Creature.IsDead)
            return;
        var choices = save.StoredCards.Select(CardModel.FromSerializable).ToArray();
        foreach (var card in choices)
            combat.AddCard(card, player);
        try
        {
            var selected = (await CardSelectCmd.FromSimpleGrid(context, choices, player,
                Select(RoomEventProgress.Text("RECYCLE", "BORROW_PROMPT"), 0, 1))).FirstOrDefault();
            if (selected != null && !CombatManager.Instance.IsOverOrEnding && !player.Creature.IsDead)
                await CardPileCmd.AddGeneratedCardToCombat(selected, PileType.Hand, player);
        }
        finally
        {
            foreach (var card in choices.Where(c => c.Pile == null && !c.HasBeenRemovedFromState))
                combat.RemoveCard(card);
        }
    }
}

public sealed partial class MapForMap() : RoomEvent("M4M", 0)
{
    public override bool IsAllowed(IRunState runState) => base.IsAllowed(runState) &&
        runState.Players.Any(p => Character.LightMode.For(p) ? Effects(p).Length > 0 : Available(p) != (false, false));

    private static (bool Swap, bool Move) Available(Player player)
    {
        var deck = player.Deck.Cards;
        bool CanSwap(CardModel card) => card.Enchantment != null && deck.Any(other => CanExchange(card, other));
        bool CanMove(CardModel card) => card.Enchantment is { } enchant &&
            deck.Any(other => other.Enchantment == null && enchant.CanEnchant(other));
        bool swap = deck.Any(CanSwap);
        bool move = (!Character.LightMode.For(player) || player.Gold >= 35) && deck.Any(CanMove);
        return (swap, move);
    }

    protected override IReadOnlyList<EventOption> GenerateInitialOptions()
    {
        if (Light) return TradeOptions();
        var (swap, move) = Available(Player);
        if (!swap && !move)
            return [Leave()];
        return [Choice("SWAP", swap ? Swap : null, Text("SWAP_RULE")),
            Choice(Light ? "MOVE" : "COPY", move ? Move : null, Text($"TRANSFER_RULE.{Mode}")), Leave()];
    }

    private static bool CanExchange(CardModel first, CardModel second) => first != second &&
        first.Enchantment is { } left && second.Enchantment is { } right &&
        CanApplyAfterClearing(left, second) && CanApplyAfterClearing(right, first);

    private static bool CanApplyAfterClearing(EnchantmentModel enchant, CardModel target)
    {
        var snapshot = target.ToSerializable();
        snapshot.Enchantment = null;
        var blank = CardModel.FromSerializable(snapshot);
        blank.Owner = target.Owner;
        return !blank.Keywords.Contains(CardKeyword.Unplayable) && enchant.CanEnchant(blank);
    }

    private async Task Swap()
    {
        var first = (await CardSelectCmd.FromDeckGeneric(Player, Select(Text("BUTTON.SWAP"), 0, 1),
            card => Player.Deck.Cards.Any(other => CanExchange(card, other)))).FirstOrDefault();
        if (first == null)
        {
            Show("INTRO", GenerateInitialOptions());
            return;
        }
        var second = (await CardSelectCmd.FromDeckGeneric(Player, Select(Text("BUTTON.SWAP"), 0, 1),
            card => CanExchange(first, card))).FirstOrDefault();
        if (second == null || !CanExchange(first, second))
        {
            Show("INTRO", GenerateInitialOptions());
            return;
        }
        var left = first.Enchantment!.ToSerializable();
        var right = second.Enchantment!.ToSerializable();
        try
        {
            CardCmd.ClearEnchantment(first);
            CardCmd.ClearEnchantment(second);
            Apply(first, right);
            Apply(second, left);
        }
        catch
        {
            CardCmd.ClearEnchantment(first);
            CardCmd.ClearEnchantment(second);
            Apply(first, left);
            Apply(second, right);
            throw;
        }
        Finish("SWAP");
    }

    private async Task Move()
    {
        var label = Text(Light ? "BUTTON.MOVE" : "BUTTON.COPY");
        var source = (await CardSelectCmd.FromDeckGeneric(Player, Select(label, 0, 1),
            card => card.Enchantment is { } e && Player.Deck.Cards.Any(c => c.Enchantment == null && e.CanEnchant(c))))
            .FirstOrDefault();
        if (source?.Enchantment is not { } enchant)
        {
            Show("INTRO", GenerateInitialOptions());
            return;
        }
        var targets = (await CardSelectCmd.FromDeckGeneric(Player, Select(label, 0, Light ? 1 : 3),
            card => card.Enchantment == null && enchant.CanEnchant(card))).ToArray();
        if (targets.Length == 0 || Light && Player.Gold < 35)
        {
            Show("INTRO", GenerateInitialOptions());
            return;
        }
        var saved = enchant.ToSerializable();
        List<CardModel> changed = [];
        try
        {
            foreach (var target in targets)
            {
                Apply(target, saved);
                changed.Add(target);
            }
            if (Light)
            {
                CardCmd.ClearEnchantment(source);
                await PlayerCmd.LoseGold(35, Player, GoldLossType.Spent);
            }
        }
        catch
        {
            foreach (var target in changed)
                CardCmd.ClearEnchantment(target);
            if (source.Enchantment == null)
                Apply(source, saved);
            throw;
        }
        Finish(Light ? "LIGHT_MOVE" : "NORMAL_COPY");
    }

    private static void Apply(CardModel card, SerializableEnchantment saved)
    {
        var effect = EnchantmentModel.FromSerializable(saved);
        CardCmd.Enchant(effect, card, effect.Amount);
    }
}
