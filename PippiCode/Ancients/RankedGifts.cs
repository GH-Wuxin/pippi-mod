using System.Runtime.CompilerServices;
using HarmonyLib;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.Factories;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Odds;
using MegaCrit.Sts2.Core.Random;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Saves.Runs;
using Pippi.PippiCode.Cards;
using Pippi.PippiCode.Progression.Events;

namespace Pippi.PippiCode.Ancients;

internal static class RankedGifts
{
    internal static bool Counts(CombatRoom room) => room.Encounter is not SectionEncounter &&
        !RoomEventProgress.ForCombat(room.CombatState).CutTimedOut;

    internal static Task<RelicModel> GiveRareRelic(Player player)
    {
        // The grab bag returns a shared template. Only a mutable copy can belong to a player.
        var gift = RelicFactory.PullNextRelicFromFront(player, RelicRarity.Rare);
        return RelicCmd.Obtain(gift.ToMutable(), player);
    }

    internal static bool Chart(CardModel c) => c is BeatmapCard || TwinDeckMarks.IsChart(c);

    internal static List<T> Draw<T>(IEnumerable<T> choices, Rng rng, int count)
    {
        var pool = choices.ToList();
        var result = new List<T>();
        while (result.Count < count && pool.Count != 0)
        {
            int i = rng.NextInt(pool.Count);
            result.Add(pool[i]);
            pool.RemoveAt(i);
        }
        return result;
    }

    internal static List<T> ThreeWithGuest<T>(IEnumerable<T> pool, T guest, Rng rng, bool eligible)
    {
        bool include = eligible && rng.NextInt(7) == 0;
        var chosen = Draw(pool, rng, include ? 2 : 3);
        if (include) chosen.Insert(rng.NextInt(chosen.Count + 1), guest);
        return chosen;
    }

    internal static bool HasPick(Player player) => LightHandLimit.Enabled(player) &&
        player.GetRelic<FirstPick>() is { IsMelted: false };

    // Work on a copy. The original options are serialized with the reward and
    // must never hold a filter delegate created by this relic.
    [HarmonyPatch(typeof(CardFactory), nameof(CardFactory.CreateForReward),
        typeof(Player), typeof(int), typeof(CardCreationOptions))]
    private static class ShortList
    {
        private static void Prefix(Player player, ref int cardCount, ref CardCreationOptions options)
        {
            if (cardCount <= 0 || !options.Flags.HasFlag(CardCreationFlags.IsCardReward) || !HasPick(player)) return;
            var filter = options.CardPoolFilter;
            var copy = (options with { }).WithFilter(c => c.Rarity != CardRarity.Common && (filter == null || filter(c)));
            int available = copy.GetPossibleCards(player).Where(c => c.IsAllowedInRun(player.RunState))
                .DistinctBy(c => c.Id).Take(cardCount).Count();
            // Respect fixed pools with no eligible alternatives.
            if (available == 0) return;
            cardCount = Math.Min(available, Math.Max(1, cardCount - 1));
            options = copy;
        }
    }

    // Reject the common interval before updating the native pity counter.
    // Shop rolls and fixed rewards never enter this scope.
    [HarmonyPatch(typeof(CardFactory), "RollForRarity")]
    private static class RestrictedRoll
    {
        [ThreadStatic] internal static bool Active;
        private static void Prefix(Player player, CardCreationOptions options,
            HashSet<CardRarity> allowedRarities, out bool __state)
        {
            __state = Active;
            Active = options.Flags.HasFlag(CardCreationFlags.IsCardReward) && HasPick(player) &&
                !allowedRarities.Contains(CardRarity.Common) &&
                (allowedRarities.Contains(CardRarity.Rare) || allowedRarities.Contains(CardRarity.Uncommon));
        }
        private static void Finalizer(bool __state) => Active = __state;
    }

    [HarmonyPatch]
    private static class ConditionalOdds
    {
        private static IEnumerable<System.Reflection.MethodBase> TargetMethods()
        {
            yield return AccessTools.Method(typeof(CardRarityOdds), nameof(CardRarityOdds.RollWithoutChangingFutureOdds),
                [typeof(CardRarityOddsType), typeof(float), typeof(Rng)]);
            yield return AccessTools.Method(typeof(CardRarityOdds), nameof(CardRarityOdds.RollWithBaseOdds));
        }

        private static void Postfix(CardRarityOdds __instance, CardRarityOddsType type, Rng? rngOverride,
            ref CardRarity __result, object[] __args)
        {
            if (!RestrictedRoll.Active || __result != CardRarity.Common) return;
            RestrictedRoll.Active = false;
            try
            {
                float offset = __args.Length == 3 ? (float)__args[1] : 0;
                for (int i = 0; i < 64 && __result == CardRarity.Common; i++)
                    __result = __instance.RollWithoutChangingFutureOdds(type, offset, rngOverride);
                if (__result == CardRarity.Common) __result = CardRarity.Uncommon;
            }
            finally { RestrictedRoll.Active = true; }
        }
    }
}

public sealed partial class Rice
{
    [SavedProperty] public int RiceRewards { get; set; }
    public override bool ShowCounter => Revised && !IsUsedUp;
    public override int DisplayAmount => 3 - RiceRewards;
    public override bool IsUsedUp => Revised && RiceRewards >= 3;
    private readonly ConditionalWeakTable<CardCreationOptions, object> _seen = new();

    public override bool TryModifyCardRewardOptionsLate(Player player, List<CardCreationResult> cards,
        CardCreationOptions options)
    {
        if (!Revised || player != Owner || !options.Flags.HasFlag(CardCreationFlags.IsCardReward) ||
            IsMelted || cards.Count == 0) return false;
        bool reroll = _seen.TryGetValue(options, out _);
        if (!reroll && IsUsedUp) return false;
        var pool = GiftCards(player, CardType.Attack).Where(c =>
            (c.Rarity == CardRarity.Uncommon || c.Rarity == CardRarity.Common && !RankedGifts.HasPick(player)) &&
            c is (Cards.Stream or AFoolMoonNight or RepeatSlider or FingerSwitch or TouchDeviceMod
                or ChordSnap or FirstStorm or BassdropFreaks or CantDefeatAirman or Down) &&
            cards.All(other => other.Card.Id != c.Id)).OrderBy(c => c.Id.Entry, StringComparer.Ordinal).ToArray();
        if (pool.Length == 0) return false;
        var next = (options.RngOverride ?? player.PlayerRng.Rewards).NextItem(pool)!;
        var result = new CardCreationResult(player.RunState.CreateCard(next, player));
        cards.Add(result);
        if (!reroll)
        {
            _seen.Add(options, new object());
            RiceRewards++;
            InvokeDisplayAmountChanged();
        }
        Flash();
        return true;
    }
}
