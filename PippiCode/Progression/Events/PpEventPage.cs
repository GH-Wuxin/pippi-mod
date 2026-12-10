using System.Reflection;
using System.Runtime.CompilerServices;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Events;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Events;
using PippiCharacter = Pippi.PippiCode.Character.Pippi;

namespace Pippi.PippiCode.Progression;

internal sealed partial class PpEventPage
{
    internal static readonly Action<EventModel, LocString, IEnumerable<EventOption>> Show =
        AccessTools.Method(typeof(EventModel), "SetEventState").CreateDelegate<Action<EventModel, LocString, IEnumerable<EventOption>>>();
    internal static readonly Action<EventModel, LocString> Finish =
        AccessTools.Method(typeof(EventModel), "SetEventFinished").CreateDelegate<Action<EventModel, LocString>>();
    internal static readonly FieldInfo Callback = AccessTools.Field(typeof(EventOption), "<OnChosen>k__BackingField");
    internal static readonly ConditionalWeakTable<EventModel, Visit> Visits = new();
    internal sealed class Visit
    {
        public bool TabletProtected;
        public int PaidHolds;
        public bool Navigating;
        public bool Busy;
    }

    internal sealed record Offer(Player Owner, EventOption Button, EventOption? Original, Func<Task<bool>> Pay);
    private readonly EventModel room;
    private readonly LocString description;
    private readonly List<EventOption> originals;
    private readonly List<Offer> offers = [];
    private readonly Visit visit;
    private Action? reopen;
    private Player Owner => room.Owner!;
    private bool InParty => Owner.RunState.Players.Count > 1;

    private PpEventPage(EventModel room, LocString description, List<EventOption> originals)
    {
        this.room = room;
        this.description = description;
        this.originals = originals;
        visit = Visits.GetOrCreateValue(room);
    }

    [HarmonyPatch(typeof(EventModel), "SetEventState")]
    private static class Populate
    {
        private static void Prefix(EventModel __instance, ref LocString description, ref IEnumerable<EventOption> eventOptions)
        {
            var room = __instance;
            if (room.Owner is not { } owner || !IsIncluded(room) ||
                owner.Character is not PippiCharacter && room is not TheLanternKey)
                return;
            if (Visits.GetOrCreateValue(room).Navigating) return;
            var nativeDescription = description;
            if (PpEventCosts.Current.Value is { } scope && scope.Room == room && scope.Result != null)
                description = scope.Result;
            if (room.IsFinished ||
                owner.Character is not PippiCharacter && !owner.RunState.Players.Any(p => p.Character is PippiCharacter))
                return;
            var original = eventOptions.ToList();
            if (original.Count == 0 || original.Any(o => o.TextKey.StartsWith("PIPPI_", StringComparison.Ordinal)))
                return;
            var page = new PpEventPage(room, description, original);
            page.Build(nativeDescription.LocEntryKey);
            if (page.offers.Count == 0)
            {
                eventOptions = original;
                return;
            }
            if (room.IsShared && page.InParty && room is not TheLanternKey)
            {
                foreach (var offer in page.offers)
                    PpSharedEvents.OfferPersonalPayment(offer);
                return;
            }
            if (original.Count + page.offers.Count <= 4)
                eventOptions = original.Concat(page.offers.Select(o => o.Button)).ToArray();
            else
                eventOptions = [.. original, page.Navigation("MENU", page.OpenOffers)];
        }
    }

    private void OpenOffers() =>
        Navigate(description, [.. offers.Select(o => o.Button), Navigation("BACK", Restore)]);

    private void Restore()
    {
        if (reopen == null) Show(room, description, originals);
        else reopen();
    }

    internal void Navigate(LocString body, IEnumerable<EventOption> options)
    {
        visit.Navigating = true;
        try { Show(room, body, options); }
        finally { visit.Navigating = false; }
    }

    private EventOption Navigation(string key, Action action) =>
        new EventOption(room, () => { action(); return Task.CompletedTask; }, Common(key + ".title"),
            Common(key + ".description"), "PIPPI_PP." + key, []).ThatWontSaveToChoiceHistory();

    internal static LocString Common(string key) => new("events", "PIPPI_PP." + key);
    internal static string Prefix(EventModel room, string key) => room is RoomFullOfCheese
        ? PpCheeseEvent.TextKey : $"PIPPI_PP.{room.Id.Entry}.{key}";

    internal static LocString Text(EventModel room, string key, string field, int cost,
        params (string Name, object Value)[] vars)
    {
        if (room is EndlessConveyor && field == "result") key = "SERVE";
        var text = new LocString("events", Prefix(room, key) + "." + field);
        text.Add("PpCost", cost);
        foreach (var (name, value) in vars)
            text.AddObj("Pp" + name, value);
        return text;
    }

    internal static T Property<T>(object source, string name) =>
        (T)AccessTools.Property(source.GetType(), name).GetValue(source)!;
    internal static Func<Task> NativeMethod(EventModel room, string name) =>
        AccessTools.Method(room.GetType(), name).CreateDelegate<Func<Task>>(room);

    private EventOption? Original(string suffix) =>
        originals.FirstOrDefault(o => o.TextKey.EndsWith(".options." + suffix, StringComparison.Ordinal) && !o.IsLocked);
    private bool Has(string suffix) => Original(suffix) != null;
    private bool HasPrefix(string suffix) => originals.Any(o => o.TextKey.Contains(".options." + suffix, StringComparison.Ordinal));

    // Native choices retain their reward factories, random rolls, follow-up pages and event-specific visuals.
    private void Native(string key, string suffix, int price, PpWaiver waiver,
        params (string, object)[] vars)
    {
        if (Original(suffix) is { } option && Callback.GetValue(option) is Func<Task> call)
            Add(key, price, call, false, waiver, option, vars: vars);
    }

    internal void Reward(string key, int price, Func<Task> action, params (string, object)[] vars) =>
        Add(key, price, action, true, vars: vars);

    private void Add(string key, int price, Func<Task> resolve, bool finish,
        PpWaiver waiver = PpWaiver.None, EventOption? origin = null, string resultField = "result",
        (string, object)[]? vars = null, Func<Task<Func<Task>?>>? prepare = null)
    {
        if (!PpEventCosts.CanWaive(room, waiver)) return;
        price = PpWallet.EventPrice(Owner, price);
        vars ??= [];
        bool affordable = PpWallet.Balance(Owner) >= price;
        var result = Text(room, key, resultField, price, vars);
        bool sharedRoute = room.IsShared && InParty && origin != null;
        async Task<bool> Pay()
        {
            if (visit.Busy || room.IsFinished || !ReferenceEquals(room.Description, description)) return true;
            visit.Busy = true;
            try
            {
                if (!PpEventCosts.CanWaive(room, waiver)) return false;
                var effect = prepare == null ? resolve : await prepare();
                if (effect == null || !PpEventCosts.CanWaive(room, waiver) || PpWallet.Balance(Owner) < price)
                {
                    if (!sharedRoute) Restore();
                    return false;
                }
                var before = new EventInventory(Owner);
                var flags = (visit.TabletProtected, visit.PaidHolds);
                if (!PpWallet.TrySpend(Owner, price)) { if (!sharedRoute) Restore(); return false; }
                var previous = PpEventCosts.Current.Value;
                PpEventCosts.Current.Value = new(room, waiver, result);
                try
                {
                    await effect();
                    if (finish) Finish(room, result);
                }
                catch (Exception error)
                {
                    PpEventCosts.Current.Value = previous;
                    PpWallet.Refund(Owner, price);
                    MainFile.Logger.Error($"Paid event {room.Id}/{key} was interrupted: {error}");
                    if (!room.IsFinished)
                    {
                        if (ReferenceEquals(room.Description, description) && before.Matches(Owner) && !sharedRoute)
                        {
                            (visit.TabletProtected, visit.PaidHolds) = flags;
                            Restore();
                        }
                        else Finish(room, Common("REFUNDED"));
                    }
                }
                finally { PpEventCosts.Current.Value = previous; }
                return true;
            }
            finally { visit.Busy = false; }
        }
        var button = new EventOption(room, affordable ? Pay : null, Text(room, key, "title", price, vars),
            Text(room, key, "description", price, vars), Prefix(room, key), origin?.HoverTips ?? []);
        offers.Add(new(Owner, button, origin, Pay));
    }

    // Only reopen an interrupted purchase if doing so cannot repeat a grant or a card change.
    private sealed class EventInventory(Player owner)
    {
        private readonly (int, int, int) stats = (owner.Gold, owner.Creature.CurrentHp, owner.Creature.MaxHp);
        private readonly RelicModel[] relics = [.. owner.Relics];
        private readonly PotionModel?[] potions = [.. owner.PotionSlots];
        private readonly (CardModel, int, EnchantmentModel?, int?)[] cards = owner.Deck.Cards.Select(CardState).ToArray();
        private static (CardModel, int, EnchantmentModel?, int?) CardState(CardModel c) =>
            (c, c.CurrentUpgradeLevel, c.Enchantment, c.Enchantment?.Amount);
        internal bool Matches(Player p) => stats == (p.Gold, p.Creature.CurrentHp, p.Creature.MaxHp) &&
            relics.SequenceEqual(p.Relics) && potions.SequenceEqual(p.PotionSlots) && cards.SequenceEqual(p.Deck.Cards.Select(CardState));
    }
}
