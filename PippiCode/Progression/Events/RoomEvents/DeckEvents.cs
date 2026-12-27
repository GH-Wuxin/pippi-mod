using Pippi.PippiCode.Cards;
using Pippi.PippiCode.Character;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Gold;
using MegaCrit.Sts2.Core.Events;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Runs;
using Pippi.PippiCode.Ancients;
using Pippi.PippiCode.Relics;
using PippiCharacter = Pippi.PippiCode.Character.Pippi;

namespace Pippi.PippiCode.Progression.Events;

public sealed class F2() : RoomEvent("F2", 1)
{
    protected override bool HasRankedIntro => true;
    private int Price => _seen == 1 ? 5 : 10;
    internal const int PpPrice = 50;
    internal const int GoldPrice = 30;
    private IReadOnlyList<CardModel> _offers = [];
    private int _seen;
    private int _index;

    protected override IReadOnlyList<EventOption> GenerateInitialOptions()
    {
        _offers = Light ? RollCards((CardRarity.Common, 1), (CardRarity.Uncommon, 1), (CardRarity.Rare, 1))
            .OrderBy(c => c.Rarity).ToArray()
            : RollCards((CardRarity.Rare, 3), (CardRarity.Uncommon, 2));
        _seen = Math.Min(_offers.Count, 1);
        _index = 0;
        return Options();
    }

    private IReadOnlyList<EventOption> Options()
    {
        if (_seen == 0)
            return [Leave()];

        var card = _offers[_index];
        var description = Text($"CURRENT.{Mode}", ("Card", card.Title));
        List<EventOption> options = [];
        if (_index + 1 < _seen)
            options.Add(Choice("NEXT", () => TurnPage(_index + 1), Text("FLIP")));
        else if (_index + 1 < _offers.Count)
        {
            if (Light)
                options.Add(Choice("NEXT", PayLife, Text(_seen == 1 ? "UNCOMMON" : "RARE")).ThatDoesDamage(Price));
            else
            {
                if (Player.Character is PippiCharacter)
                    options.Add(Choice("NEXT_PP", PpWallet.Balance(Player) >= PpPrice ? PayPp : null, Text("COST_PP")));
                options.Add(Choice("NEXT_GOLD", Player.Gold >= GoldPrice ? PayGold : null, Text("COST_GOLD")));
            }
        }
        if (_index > 0)
            options.Add(Choice("BACK", () => TurnPage(_index - 1), Text("BACK_RULE")));
        options.Add(Choice("TAKE", Take, description, [new CardHoverTip(card)]));
        if (!Light)
            options.Add(Leave());
        return options;
    }

    private async Task PayLife()
    {
        await LoseHp(Price);
        if (!Player.Creature.IsDead)
            await TurnPage(_index + 1);
    }

    private Task PayPp() =>
        TurnPage(PpWallet.TrySpend(Player, PpPrice) ? _index + 1 : _index);

    private async Task PayGold()
    {
        if (Player.Gold < GoldPrice)
        {
            await TurnPage(_index);
            return;
        }
        await PlayerCmd.LoseGold(GoldPrice, Player, GoldLossType.Spent);
        await TurnPage(_index + 1);
    }

    private Task TurnPage(int index)
    {
        _index = index;
        _seen = Math.Max(_seen, _index + 1);
        Show("INTRO", Options());
        return Task.CompletedTask;
    }

    private async Task Take()
    {
        var selected = Light ? [_offers[_index]] : await PickCards(_offers.Take(_seen).ToArray(), 0, 2);
        if (selected.Length == 0)
        {
            Show("INTRO", Options());
            return;
        }
        foreach (var card in selected)
        {
            if (!Light && !card.EnergyCost.CostsX)
                TwinDeckMarks.ReduceEnergyCost(card, 1);
        }
        await DeckPreview.Add(selected);
        Finish(Light ? "PICKED" : "TAKE");
    }

    protected override void OnEventFinished() => RemoveUnused(_offers);
}

public sealed class Retry() : RoomEvent("RETRY", 1)
{
    private const int MaxHpCost = 5;
    private const int LeaveGold = 20;
    private bool CanTake => Player.Creature.MaxHp > MaxHpCost && Player.GetRelic<RetryRelic>() == null;

    protected override IReadOnlyList<EventOption> GenerateInitialOptions()
    {
        var relic = ModelDb.Relic<RetryRelic>();
        return [
            Choice("TAKE", CanTake ? Take : null, Text("TAKE_RULE"), relic.HoverTips).ThatDecreasesMaxHp(MaxHpCost),
            Choice("LEAVE_GOLD", TakeGold, Text("LEAVE_RULE"))
        ];
    }

    private async Task Take()
    {
        if (!CanTake)
        {
            Show("INTRO", GenerateInitialOptions());
            return;
        }

        await CreatureCmd.LoseMaxHp(new ThrowingPlayerChoiceContext(), Player.Creature, MaxHpCost, null);
        if (Player.Creature.IsDead)
            return;
        await RelicCmd.Obtain(ModelDb.Relic<RetryRelic>().ToMutable(), Player);
        FinishMode();
    }

    private async Task TakeGold()
    {
        await PlayerCmd.GainGold(LeaveGold, Player);
        Finish("LEAVE");
    }
}

public sealed class MapPack() : RoomEvent("MAP_PACK", 1)
{
    protected override bool HasRankedIntro => true;
    public override string CustomInitialPortraitPath => Light
        ? MainFile.ResPath + "/images/events/pippi_beatmap_pack.png" : base.CustomInitialPortraitPath;
    private IReadOnlyList<CardModel> _offers = [];
    internal static readonly (string Name, int White, int Blue, int Gold, int WipCount)[] Packs =
        [("EASY", 7, 4, 1, 0), ("HARD", 4, 5, 2, 3), ("INSANE", 0, 3, 4, 6)];

    protected override IReadOnlyList<EventOption> GenerateInitialOptions()
    {
        if (Light)
        {
            var options = Packs.Select(pack => Choice(pack.Name, () => Download(pack),
                tips: pack.WipCount > 0 ? [new CardHoverTip(ModelDb.Card<Wip>())] : null)).ToList();
            options.Add(Choice("CLOSE", () => { Finish("CLOSE"); return Task.CompletedTask; }));
            return options;
        }
        _offers = RollCards((CardRarity.Common, 2), (CardRarity.Uncommon, 2), (CardRarity.Rare, 2));
        return Options();
    }

    private async Task Download((string Name, int White, int Blue, int Gold, int WipCount) pack)
    {
        var cards = new List<CardModel>();
        void Add(CardRarity rarity, int amount)
        {
            var pool = Wip.Songs(Player, rarity);
            for (int i = 0; i < amount; ++i)
            {
                if (pool.Count == 0) pool = Wip.Songs(Player, rarity);
                var index = Rng.NextInt(pool.Count);
                cards.Add(Player.RunState.CreateCard(pool[index], Player));
                pool.RemoveAt(index);
            }
        }
        Add(CardRarity.Common, pack.White);
        Add(CardRarity.Uncommon, pack.Blue);
        Add(CardRarity.Rare, pack.Gold);
        for (int i = 0; i < pack.WipCount; ++i)
            cards.Add(Player.RunState.CreateCard(ModelDb.Card<Wip>(), Player));
        await DeckPreview.Add(cards);
        Finish(pack.Name);
    }

    private IReadOnlyList<EventOption> Options() =>
        [Choice("OPEN", Pick, Text("OPEN_RULE"), _offers.Select(c => (IHoverTip)new CardHoverTip(c))), Leave()];

    private async Task Pick()
    {
        var chosen = await PickCards(_offers, 0, _offers.Count);
        if (chosen.Length == 0)
        {
            Show("INTRO", Options());
            return;
        }
        await DeckPreview.Add(chosen);
        Finish("NORMAL_PICK");
    }

    protected override void OnEventFinished() => RemoveUnused(_offers);
}

public sealed class AutoPlayRoom() : RoomEvent("AUTO", 3)
{
    // Legacy signed markers retain their cost when a pre-update save is resumed.
    internal const int LightOpeningEnergyCost = 2;
    internal const int BindCost = 31;
    protected override bool HasRankedIntro => true;
    private bool CanBind => Player.Creature.MaxHp > BindCost && Player.Deck.Cards.Any(AutoStart.Eligible);
    protected override LocString Rules => Light
        ? Text("RULES.LIGHT", ("Energy", LightOpeningEnergyCost))
        : base.Rules;

    public override bool IsAllowed(IRunState runState) =>
        base.IsAllowed(runState) && runState.Players.Any(p => p.Deck.Cards.Any(IsPower));

    protected override IReadOnlyList<EventOption> GenerateInitialOptions() =>
        Player.Deck.Cards.Any(IsPower)
            ? [Light ? Choice("BIND", CanBind ? Bind : null, tips: WithRules()).ThatDecreasesMaxHp(BindCost)
                     : Choice("BIND", Bind, tips: WithRules()),
                Choice("MANUAL", Manual)]
            : [Leave()];

    private static bool IsPower(CardModel card) => card.Type == CardType.Power;

    private async Task Manual()
    {
        var cards = (await CardSelectCmd.FromDeckGeneric(Player,
            Select(Text("MANUAL_PROMPT"), 1, Light ? 1 : 2), IsPower)).ToArray();
        if (cards.Length == 0)
        {
            Show("INTRO", GenerateInitialOptions());
            return;
        }
        foreach (var card in cards)
        {
            EventCardMarks.ClearAuto(card);
            TwinDeckMarks.MakeInnate(card);
            if (card.EnergyCost.CostsX) continue;
            if (!Light) TwinDeckMarks.MakeFree(card);
        }
        Finish(Light ? "BY_HAND" : "MANUAL");
    }

    private async Task Bind()
    {
        if (Light)
        {
            var selected = (await CardSelectCmd.FromDeckGeneric(Player,
                Select(Text("PROMPT"), 0, 1), AutoStart.Eligible)).FirstOrDefault();
            if (selected == null || !CanBind || !AutoStart.Eligible(selected))
            {
                Show("INTRO", GenerateInitialOptions());
                return;
            }
            await CreatureCmd.LoseMaxHp(new ThrowingPlayerChoiceContext(), Player.Creature, BindCost, null);
            if (Player.Creature.IsDead) return;
            EventCardMarks.ClearAuto(selected);
            CardCmd.Enchant(ModelDb.Enchantment<AutoStart>().ToMutable(), selected, 1);
            Finish("LIGHT");
            return;
        }
        var picked = (await CardSelectCmd.FromDeckGeneric(Player,
            Select(Text("PROMPT"), 0, 2), IsPower)).ToArray();
        if (picked.Length == 0)
        {
            SetEventFinished(InitialDescription);
            return;
        }
        int sequence = Player.Deck.Cards.Select(EventCardMarks.AutoOrder).DefaultIfEmpty().Max();
        foreach (var card in picked)
            EventCardMarks.MarkAuto(card, ++sequence, Light);
        FinishMode();
    }
}

public sealed partial class KeepHighScore() : RoomEvent("HIGH_SCORE", 3)
{
    private static bool CanKeep(IEnumerable<CardModel> deck, CardModel card) =>
        card.Type is CardType.Attack or CardType.Skill &&
        deck.Any(other => other != card && other.Id == card.Id && other.IsRemovable);

    public override bool IsAllowed(IRunState runState) => base.IsAllowed(runState) &&
        runState.Players.Any(p => LightMode.For(p) ? RoomEventProgress.Get(p).Best != null : p.Deck.Cards.Any(c => CanKeep(p.Deck.Cards, c)));

    protected override IReadOnlyList<EventOption> GenerateInitialOptions() =>
        Light ? BestOptions() : Player.Deck.Cards.Any(c => CanKeep(Player.Deck.Cards, c)) ? [Choice("KEEP", Keep, tips: WithRules()), Choice("ALL", KeepAll)] : [Leave()];

    private async Task KeepAll()
    {
        var chosen = (await CardSelectCmd.FromDeckGeneric(Player, Select(Text("ALL_PROMPT"), 1, 1),
            card => CanKeep(Player.Deck.Cards, card))).FirstOrDefault();
        if (chosen == null)
        {
            Show("INTRO", GenerateInitialOptions());
            return;
        }
        foreach (var card in Player.Deck.Cards.Where(c => Light ? c == chosen : c.Id == chosen.Id))
            EventCardMarks.KeepCopy(card, Light);
        Finish("ALL");
    }

    private async Task Keep()
    {
        var kept = (await CardSelectCmd.FromDeckGeneric(Player, Select(Text("PROMPT"), 1, 1),
            card => CanKeep(Player.Deck.Cards, card))).FirstOrDefault();
        if (kept == null)
        {
            Show("INTRO", GenerateInitialOptions());
            return;
        }
        await Remove(kept);
    }

    private async Task Remove(CardModel kept)
    {
        var duplicates = Player.Deck.Cards.Count(other => other != kept && other.Id == kept.Id && other.IsRemovable);
        if (duplicates == 0)
        {
            Show("INTRO", GenerateInitialOptions());
            return;
        }
        var removed = (await CardSelectCmd.FromDeckForRemoval(Player,
            Select(CardSelectorPrefs.RemoveSelectionPrompt, 1, Math.Min(2, duplicates)),
            card => card != kept && card.Id == kept.Id)).ToArray();
        if (removed.Length == 0)
        {
            Show("INTRO", GenerateInitialOptions());
            return;
        }
        await CardPileCmd.RemoveFromDeck(removed);
        EventCardMarks.MarkScore(kept, removed.Length, Light);
        FinishMode();
    }
}
