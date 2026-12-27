using System.Runtime.CompilerServices;
using HarmonyLib;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Gold;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.Events;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Rewards;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Saves.Runs;
using PippiCharacter = Pippi.PippiCode.Character.Pippi;

namespace Pippi.PippiCode.Progression.Events;

internal sealed class RelicLoan
{
    public bool Light { get; set; }
    public bool Trial { get; set; }
    public int Remaining { get; set; } = 2;
    public SerializableRelic? Collateral { get; set; }
    public int CollateralIndex { get; set; } = -1;
    public List<ModelId> Borrowed { get; set; } = [];
}

public sealed class Qualified() : RoomEvent("QUALIFIED", 2)
{
    protected override bool HasRankedIntro => true;
    private RelicModel[] _candidates = [];

    private static IEnumerable<RelicModel> Collateral(Player p, bool commonOnly) =>
        p.Relics.Where(r => r.Rarity == RelicRarity.Common || !commonOnly && r.Rarity == RelicRarity.Uncommon);

    private static readonly string[] CombatMethods =
    [
        nameof(AbstractModel.BeforeCombatStart), nameof(AbstractModel.AfterPlayerTurnStart),
        nameof(AbstractModel.AfterEnergyReset), nameof(AbstractModel.ModifyHandDraw),
        nameof(AbstractModel.ModifyDamageAdditive), nameof(AbstractModel.ModifyDamageMultiplicative),
        nameof(AbstractModel.AfterCardPlayed), nameof(AbstractModel.AfterDamageReceived),
        nameof(AbstractModel.BeforeHandDraw), nameof(AbstractModel.AfterSideTurnStart),
        nameof(AbstractModel.AfterSideTurnEnd), nameof(AbstractModel.AfterPlayerTurnStartLate),
        nameof(AbstractModel.ModifyMaxEnergy), nameof(AbstractModel.TryModifyEnergyCostInCombat)
    ];

    private static bool HasOngoingEffect(RelicModel relic) => !relic.HasUponPickupEffect &&
        relic.ShouldReceiveCombatHooks && CombatMethods.Any(name =>
            relic.GetType().GetMethod(name)?.DeclaringType != typeof(RelicModel).GetMethod(name)?.DeclaringType);

    private static bool CanBorrow(Player player, bool light) => RoomEventProgress.Get(player).Loan == null &&
        RoomRelics.Available(player, RelicRarity.Rare).Count(HasOngoingEffect) >= (light ? 2 : 3);

    public override bool IsAllowed(IRunState runState) => base.IsAllowed(runState) &&
        runState.Players.Any(p => CanBorrow(p, Character.LightMode.For(p)));

    protected override IReadOnlyList<EventOption> GenerateInitialOptions()
    {
        if (!CanBorrow(Player, Light))
            return [Leave()];
        if (_candidates.Length == 0)
            _candidates = RoomRelics.Roll(Player, Rng, RelicRarity.Rare, Light ? 2 : 3, HasOngoingEffect);
        var tips = _candidates.SelectMany(r => r.HoverTips).ToArray();
        if (Light) return [Choice("TRIAL", Borrow, tips: WithRules(tips)),
            Choice("RANKED", Collateral(Player, false).Any() ? Ranked : null, tips: tips), Leave()];
        return [Choice("BORROW_TWO", Borrow, tips: WithRules(tips)), Choice("RANKED", Ranked, tips: tips)];
    }

    private async Task Ranked()
    {
        var picked = await RelicSelectCmd.FromChooseARelicScreen(Player, _candidates.Select(r => r.ToMutable()).ToArray());
        if (picked == null)
        {
            Show("INTRO", GenerateInitialOptions());
            return;
        }
        if (Light)
        {
            var price = await RelicSelectCmd.FromChooseARelicScreen(Player, Collateral(Player, false).ToArray());
            if (price == null)
            {
                Show("INTRO", GenerateInitialOptions());
                return;
            }
            await RelicCmd.Remove(price);
        }
        Player.RelicGrabBag.Remove(picked.CanonicalInstance);
        Player.RunState.SharedRelicGrabBag.Remove(picked.CanonicalInstance);
        await RelicCmd.Obtain(picked, Player);
        Finish("RANKED_" + Mode);
    }

    private async Task Borrow()
    {
        var offers = _candidates.Select(r => r.ToMutable()).ToList();
        List<RelicModel> selected = [];
        for (int i = 0; i < (Light ? 1 : 2); ++i)
        {
            var relic = await RelicSelectCmd.FromChooseARelicScreen(Player, offers);
            if (relic == null)
            {
                Show("INTRO", GenerateInitialOptions());
                return;
            }
            selected.Add(relic);
            offers.Remove(relic);
        }
        var loan = new RelicLoan { Light = Light, Trial = Light, Remaining = Light ? 3 : 2 };
        loan.Borrowed.AddRange(selected.Select(r => r.Id));
        RoomEventProgress.Get(Player).Loan = loan;
        foreach (var relic in selected)
            await RelicCmd.Obtain(relic, Player);
        RoomEventProgress.Store(Player);
        Finish($"{Mode}_BORROWED");
    }

    internal static async Task AfterBattle(Player player, bool perfect)
    {
        var save = RoomEventProgress.Get(player);
        if (save.Loan is { Trial: true } trial)
        {
            var item = player.Relics.FirstOrDefault(r => trial.Borrowed.Contains(r.Id));
            if (item == null || perfect)
            {
                save.Loan = null;
                if (item != null)
                {
                    player.RelicGrabBag.Remove(item.CanonicalInstance);
                    player.RunState.SharedRelicGrabBag.Remove(item.CanonicalInstance);
                    item.Flash();
                    TrialBadge.Promote(item);
                }
            }
            else if (--trial.Remaining <= 0)
            {
                save.Loan = null;
                await RelicCmd.Remove(item);
            }
            else TrialBadge.Refresh(item);
            RoomEventProgress.Store(player);
            return;
        }
        if (save.Loan is not { } loan || --loan.Remaining > 0)
            return;
        var borrowed = player.Relics.Where(r => loan.Borrowed.Contains(r.Id)).ToArray();
        if (loan.Light)
        {
            bool keep = borrowed.Length > 0 && await ChooseSettlement(player, "LIGHT", "LIGHT_KEEP", "RETURN");
            if (!keep)
            {
                foreach (var item in borrowed)
                    await RelicCmd.Remove(item);
                if (loan.Collateral != null)
                    player.AddRelicInternal(RelicModel.FromSerializable(loan.Collateral),
                        loan.CollateralIndex < player.Relics.Count ? loan.CollateralIndex : -1);
            }
            save.Loan = null;
            RoomEventProgress.Store(player);
            return;
        }
        bool keepBoth = borrowed.Length == 2 && Collateral(player, true).Any() &&
            await ChooseSettlement(player, "NORMAL", "NORMAL_BOTH", "NORMAL_ONE");
        if (keepBoth)
        {
            var payment = await RelicSelectCmd.FromChooseARelicScreen(player, Collateral(player, true).ToArray());
            if (payment != null)
                await RelicCmd.Remove(payment);
            else
                keepBoth = false;
        }
        if (!keepBoth && borrowed.Length > 1)
        {
            var keeper = await RelicSelectCmd.FromChooseARelicScreen(player, borrowed) ?? borrowed[0];
            foreach (var item in borrowed.Where(r => r != keeper))
                await RelicCmd.Remove(item);
        }
        save.Loan = null;
        RoomEventProgress.Store(player);
    }

    private static Task<bool> ChooseSettlement(Player player, string mode, string yes, string no) =>
        PpSharedEvents.Confirm(player, RoomEventProgress.Text("QUALIFIED", "TITLE"),
            RoomEventProgress.Text("QUALIFIED", $"SETTLE.{mode}"), RoomEventProgress.Text("QUALIFIED", $"BUTTON.{yes}"),
            RoomEventProgress.Text("QUALIFIED", $"BUTTON.{no}"));
}

internal sealed class FavoriteCard
{
    public SerializableCard Card { get; set; } = new();
    public bool Taken { get; set; }
}

internal sealed class FavoriteFight
{
    public string Room { get; set; } = "";
    public List<FavoriteCard> Cards { get; set; } = [];
}

internal static class FavoriteHistory
{
    private sealed class Viewing
    {
        internal readonly Dictionary<CardModel, FavoriteCard> Seen = new(ReferenceEqualityComparer.Instance);
        internal bool Open;
    }

    private static readonly ConditionalWeakTable<CardReward, Viewing> Sessions = new();

    internal static void Track(Player p, CombatRoom room)
    {
        var save = RoomEventProgress.Get(p);
        string stamp = RoomEventProgress.Stamp(p.RunState, room);
        if (save.Favorites.Any(f => f.Room == stamp))
            return;
        save.Favorites.Add(new FavoriteFight { Room = stamp });
        RoomEventProgress.Store(p);
    }

    private static void Saw(CardReward reward, Viewing viewing)
    {
        var p = reward.Player;
        var history = RoomEventProgress.Get(p).Favorites;
        var stamp = p.RunState.CurrentRoom is CombatRoom room
            ? RoomEventProgress.Stamp(p.RunState, room)
            : $"reward-{p.RunState.CurrentActIndex}-{p.RunState.TotalFloor}";
        var fight = history.LastOrDefault(f => f.Room == stamp);
        if (fight == null)
        {
            fight = new FavoriteFight { Room = stamp };
            history.Add(fight);
        }
        foreach (var card in reward.Cards.Where(c => !viewing.Seen.ContainsKey(c)))
        {
            var saved = card.ToSerializable();
            var entry = fight.Cards.FirstOrDefault(c => !c.Taken && saved.Equals(c.Card) && !viewing.Seen.ContainsValue(c));
            if (entry == null)
            {
                entry = new FavoriteCard { Card = saved };
                fight.Cards.Add(entry);
            }
            viewing.Seen.Add(card, entry);
        }
        RoomEventProgress.Store(p);
    }

    [HarmonyPatch(typeof(CardReward), "OnSelect")]
    private static class OnSelect
    {
        private static void Prefix(CardReward __instance, out Viewing __state)
        {
            __state = Sessions.GetOrCreateValue(__instance);
            __state.Open = true;
            Saw(__instance, __state);
        }

        private static void Postfix(CardReward __instance, Viewing __state, ref Task<bool> __result) =>
            __result = Record(__instance, __state, __result);
    }

    private static async Task<bool> Record(CardReward reward, Viewing viewing, Task<bool> original)
    {
        try
        {
            var result = await original;
            foreach (var (card, entry) in viewing.Seen)
                if (!entry.Taken && card.Pile?.Type == PileType.Deck)
                {
                    entry.Taken = true;
                    if (reward.Player.GetRelic<Ancients.Stacking>() is { } stacking)
                        await stacking.CopyReward(card);
                }
            RoomEventProgress.Store(reward.Player);
            return result;
        }
        finally
        {
            viewing.Open = false;
        }
    }

    [HarmonyPatch(typeof(CardReward), nameof(CardReward.Reroll))]
    private static class OnReroll
    {
        private static void Postfix(CardReward __instance)
        {
            if (Sessions.TryGetValue(__instance, out var session) && session.Open)
                Saw(__instance, session);
        }
    }
}

public sealed class Favorites() : RoomEvent("FAVORITES", 0)
{
    protected override bool HasRankedIntro => true;
    private readonly record struct Offer(CardModel Card, FavoriteCard History);
    private List<Offer> _offers = [];
    private bool HasPp(int price) => Player.Character is PippiCharacter && PpWallet.Balance(Player) >= price;

    private static IEnumerable<FavoriteCard> Candidates(Player player, bool light)
    {
        var history = RoomEventProgress.Get(player).Favorites;
        return (light ? history.TakeLast(3) : history).SelectMany(f => f.Cards).Where(c => !c.Taken);
    }

    public override bool IsAllowed(IRunState runState) => base.IsAllowed(runState) &&
        runState.Players.Any(p => Candidates(p, Character.LightMode.For(p)).Any());

    protected override IReadOnlyList<EventOption> GenerateInitialOptions()
    {
        if (Player.RunState is not RunState run)
            return [Leave()];
        _offers = Candidates(Player, Light).Select(history => new Offer(run.LoadCard(history.Card, Player), history)).ToList();
        return BrowseOptions();
    }

    private IReadOnlyList<EventOption> BrowseOptions() =>
        _offers.Count > 0 ? [Choice("LOOK", () => Look(null), tips: WithRules()), Leave()] : [Leave()];

    private async Task Look(CardModel? previous)
    {
        var picked = await PickCards(_offers.Select(o => o.Card).ToArray(), 0, Light ? 1 : 2);
        if (picked.Length == 0)
        {
            Show("INTRO", previous == null ? BrowseOptions() : LightOptions(previous));
            return;
        }
        if (Light)
            Show("INTRO", LightOptions(picked[0]));
        else
            await First(picked);
    }

    internal static int GoldPrice(CardRarity rarity) => rarity switch
    {
        CardRarity.Rare => 90, CardRarity.Uncommon => 45, _ => 30
    };

    private IReadOnlyList<EventOption> LightOptions(CardModel card)
    {
        var cost = PriceFor(Player, GoldPrice(card.Rarity));
        List<EventOption> options = [Choice("BUY", cost.Affordable ? async () =>
        {
            if (!await PayPrice(Player, cost)) { Show("INTRO", LightOptions(card)); return; }
            await Receive([card]);
            FinishMode();
        } : null, Text("BUY", ("Card", card.Title), ("Gold", cost.Gold), ("Pp", cost.Pp)), [new CardHoverTip(card)])];
        if (Player.Character is PippiCharacter)
            options.Add(CyclePayment(() => Show("INTRO", LightOptions(card))));
        if (_offers.Count > 1) options.Add(Choice("RESELECT", () => Look(card)));
        options.Add(Leave());
        return options;
    }

    private async Task First(IReadOnlyList<CardModel> picked)
    {
        await Receive(picked);
        if (_offers.All(offer => offer.History.Taken))
        {
            FinishMode();
            return;
        }
        Show("NORMAL", MoreOptions());
    }

    private IReadOnlyList<EventOption> MoreOptions()
    {
        List<EventOption> options = [Choice("GOLD_MORE", Player.Gold >= 40 ? () => More(false) : null, Text("GOLD_RULE.NORMAL"))];
        if (Player.Character is PippiCharacter)
            options.Add(Choice("PP_MORE", HasPp(80) ? () => More(true) : null, Text("PP_RULE.NORMAL")));
        options.Add(Choice("DONE", Done, Text("DONE_RULE")));
        return options;
    }

    private async Task More(bool pp)
    {
        var chosen = await PickCards(_offers.Where(o => !o.History.Taken).Select(o => o.Card).ToArray(), 0, 2);
        if (chosen.Length > 0 && await Pay(pp, 80))
        {
            await Receive(chosen);
            FinishMode();
        }
        else
            Show("NORMAL", MoreOptions());
    }

    private Task Done()
    {
        FinishMode();
        return Task.CompletedTask;
    }

    private async Task<bool> Pay(bool pp, int ppCost)
    {
        if (pp)
            return Player.Character is PippiCharacter && PpWallet.TrySpend(Player, ppCost);
        if (Player.Gold < 40)
            return false;
        await PlayerCmd.LoseGold(40, Player, GoldLossType.Spent);
        return true;
    }

    private async Task Receive(IEnumerable<CardModel> cards)
    {
        List<CardPileAddResult> added = [];
        foreach (var card in cards)
        {
            var offer = _offers.First(o => o.Card == card);
            if (offer.History.Taken)
                continue;
            var result = await CardPileCmd.Add(card, PileType.Deck);
            if (result.success)
            {
                offer.History.Taken = true;
                added.Add(result);
            }
        }
        DeckPreview.Show(added);
        RoomEventProgress.Store(Player);
    }

    protected override void OnEventFinished() => RemoveUnused(_offers.Select(o => o.Card));
}
