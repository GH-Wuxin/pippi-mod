using System.Runtime.CompilerServices;
using BaseLib.Utils;
using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Gold;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Events;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Events;
using Pippi.PippiCode.Difficulty;

namespace Pippi.PippiCode.Progression;

internal static class PippiChallengeEvents
{
    private const string KeyPrefix = "PIPPI_CHALLENGE_EVENT.";
    private static readonly SavedSpireField<Player, int> PendingDrawLoss = new(() => 0, "ChallengeOpeningDrawLoss");
    private static readonly ConditionalWeakTable<EventModel, BridgeVisit> BridgeVisits = new();

    private sealed class BridgeVisit
    {
        public int GoldRerolls;
        public bool Paying;
    }

    internal static void Initialize() => _ = PendingDrawLoss.Name;

    private static LocString Text(string key) => new("events", KeyPrefix + key);

    // Run after the pp menu is populated. Only named native/pp options are replaced.
    [HarmonyPatch(typeof(EventModel), "SetEventState")]
    private static class ChallengeOptions
    {
        [HarmonyPriority(Priority.Last)]
        private static void Prefix(EventModel __instance, LocString description, ref IEnumerable<EventOption> eventOptions)
        {
            if (__instance.Owner is not { } player || __instance.IsFinished ||
                !PippiChallengeModes.OneHp(player.RunState))
                return;

            bool perfect = PippiChallengeModes.Perfect(player.RunState);
            var original = eventOptions.ToList();
            if (original.Count == 0 || original.Any(o => o.TextKey.StartsWith(KeyPrefix, StringComparison.Ordinal)))
                return;

            var updated = new List<EventOption>(original.Count + 1);
            bool addEscape = false;
            bool changed = false;
            foreach (var option in original)
            {
                string key = Id(option);
                switch (__instance)
                {
                    case SlipperyBridge bridge when key.StartsWith("HOLD_ON_", StringComparison.Ordinal):
                        if (PpEventCosts.CanWaive(bridge, PpWaiver.Damage))
                            updated.Add(GoldReroll(bridge, player, description, option));
                        addEscape = changed = true;
                        break;
                    case DenseVegetation when key == "TRUDGE_ON":
                    case SpiritGrafter when key == "REJECTION":
                        addEscape = changed = true;
                        break;
                    default:
                        if (perfect && IsMaxHpChoice(__instance, key))
                            changed = true;
                        else
                            updated.Add(option);
                        break;
                }
            }

            if (!changed)
                return;

            // Their surviving native branches either cost HP or are locked; offer
            // the normal challenge escape even when an independent pp choice exists.
            if (perfect && (__instance is HungryForMushrooms or StoneOfAllTime) &&
                updated.Count != original.Count)
                addEscape = true;

            if (addEscape)
                updated.Add(Escape(__instance, player, penalized: true));
            else if (perfect && updated.Count != original.Count && updated.All(o => o.IsLocked))
                updated.Add(Escape(__instance, player, penalized: false));

            eventOptions = updated;
        }
    }

    private static string Id(EventOption option) =>
        option.TextKey[(option.TextKey.LastIndexOf('.') + 1)..];

    private static bool IsMaxHpChoice(EventModel room, string id) => room switch
    {
        AbyssalBaths => id is "IMMERSE" or "LINGER",
        ByrdonisNest => id == "EAT",
        EndlessConveyor => id == "CAVIAR",
        HungryForMushrooms => id == "BIG_MUSHROOM",
        MorphicGrove => id == "LONER",
        RoomFullOfCheese => id is "SEARCH" or "PIPPI_CHEESE_PP",
        StoneOfAllTime => id == "LIFT", // Same exact ID in the native and pp branches.
        WaterloggedScriptorium => id == "BLOODY_INK",
        _ => false,
    };

    private static EventOption GoldReroll(SlipperyBridge room, Player player, LocString page, EventOption native)
    {
        var visit = BridgeVisits.GetOrCreateValue(room);
        int price = visit.GoldRerolls switch { 0 => 25, 1 => 40, _ => 60 + 20 * (visit.GoldRerolls - 2) };
        var result = Text("BRIDGE.result");
        var details = Text("BRIDGE.description");
        details.Add("GoldCost", price);
        async Task Reroll()
        {
            if (visit.Paying || room.IsFinished || !ReferenceEquals(room.Description, page) ||
                player.Gold < price || !PpEventCosts.CanWaive(room, PpWaiver.Damage))
                return;
            visit.Paying = true;
            try
            {
                await PlayerCmd.LoseGold(price, player, GoldLossType.Spent);
                visit.GoldRerolls++;
                var prior = PpEventCosts.Current.Value;
                try
                {
                    PpEventCosts.Current.Value = new(room, PpWaiver.Damage, result);
                    await PpEventPage.NativeMethod(room, "HoldOn")();
                }
                finally { PpEventCosts.Current.Value = prior; }
            }
            finally { visit.Paying = false; }
        }

        return new EventOption(room, player.Gold >= price ? Reroll : null, Text("BRIDGE.title"),
            details, KeyPrefix + "BRIDGE", native.HoverTips);
    }

    private static EventOption Escape(EventModel room, Player player, bool penalized)
    {
        string key = penalized ? "ESCAPE" : "LEAVE";
        return new EventOption(room, () =>
        {
            if (!room.IsFinished)
            {
                if (penalized)
                    PendingDrawLoss[player] += 2;
                PpEventPage.Finish(room, Text(key + ".result"));
            }
            return Task.CompletedTask;
        }, Text(key + ".title"), Text(key + ".description"), KeyPrefix + key, []);
    }

    [HarmonyPatch(typeof(Hook), nameof(Hook.ModifyHandDraw))]
    private static class OpeningDrawPenalty
    {
        [HarmonyPriority(Priority.Last)]
        private static void Prefix(Player player, ref decimal originalCardCount)
        {
            if (player.PlayerCombatState is { TurnNumber: 1 } && PendingDrawLoss[player] > 0)
                originalCardCount = Math.Max(0, originalCardCount - PendingDrawLoss[player]);
        }
    }

    [HarmonyPatch(typeof(Hook), nameof(Hook.AfterCombatVictory))]
    private static class ConsumePenalty
    {
        private static void Prefix(ICombatState? combatState)
        {
            if (combatState is null)
                return;

            foreach (var player in combatState.Players)
                if (PendingDrawLoss[player] > 0)
                    PendingDrawLoss[player] = 0;
        }
    }
}
