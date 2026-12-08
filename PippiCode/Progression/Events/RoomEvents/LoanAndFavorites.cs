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
    public int Remaining { get; set; } = 2;
    public SerializableRelic? Collateral { get; set; }
    public int CollateralIndex { get; set; } = -1;
    public List<ModelId> Borrowed { get; set; } = [];
}

public sealed class Qualified() : RoomEvent("QUALIFIED", 2)
{
    private RelicModel[] _candidates = [];
    private RelicModel? _collateral;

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
        (!light || Collateral(player, false).Any()) &&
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
        return [Light ? Choice("COLLATERAL", ChooseCollateral, tips: WithRules(tips))
                : Choice("BORROW_TWO", Borrow, tips: WithRules(tips)),
            Choice("RANKED", Ranked, tips: tips)];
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

    private async Task ChooseCollateral()
    {
        _collateral = await RelicSelectCmd.FromChooseARelicScreen(Player, Collateral(Player, false).ToArray());
        if (_collateral == null)
        {
            Show("INTRO", GenerateInitialOptions());
            return;
        }
        await Borrow();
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
        var loan = new RelicLoan { Light = Light };
        if (_collateral != null && Light)
        {
            loan.Collateral = _collateral.ToSerializable();
            loan.CollateralIndex = Array.IndexOf(Player.Relics.ToArray(), _collateral);
            Player.RemoveRelicInternal(_collateral);
        }
        foreach (var relic in selected)
        {
            await RelicCmd.Obtain(relic, Player);
            loan.Borrowed.Add(relic.Id);
        }
        RoomEventProgress.Get(Player).Loan = loan;
        RoomEventProgress.Store(Player);
        Finish($"{Mode}_BORROWED");
    }

    internal static async Task AfterBattle(Player player)
    {
        var save = RoomEventProgress.Get(player);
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
        if (p.RunState.CurrentRoom is not CombatRoom room)
            return;
        var fight = RoomEventProgress.Get(p).Favorites.LastOrDefault(f => f.Room == RoomEventProgress.Stamp(p.RunState, room));
        if (fight == null)
            return;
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
                if (card.Pile?.Type == PileType.Deck)
                    entry.Taken = true;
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

    private IReadOnlyList<EventOption> LightOptions(CardModel card)
    {
        IHoverTip[] tips = [new CardHoverTip(card)];
        List<EventOption> options = [Choice("GOLD", Player.Gold >= 40 ? () => TakeLight(card, false) : null,
            Text("GOLD_RULE.LIGHT", ("Card", card.Title)), tips)];
        if (Player.Character is PippiCharacter)
            options.Add(Choice("PP", HasPp(120) ? () => TakeLight(card, true) : null,
                Text("PP_RULE.LIGHT", ("Card", card.Title)), tips));
        if (_offers.Count > 1)
            options.Add(Choice("RESELECT", () => Look(card)));
        options.Add(Leave());
        return options;
    }

    private async Task TakeLight(CardModel card, bool pp)
    {
        if (!await Pay(pp, 120))
        {
            Show("INTRO", LightOptions(card));
            return;
        }
        await Receive([card]);
        FinishMode();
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
