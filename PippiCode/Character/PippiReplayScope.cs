using System.Reflection;
using System.Threading;
using HarmonyLib;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.Entities.Potions;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using MegaCrit.Sts2.Core.Models.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.Models;

namespace Pippi.PippiCode.Character;

/// <summary>
/// Carries the native play through awaits and nested plays. Besides the explicit Pippi-card guards,
/// this also covers cards obtained from other pools. Attack buffs and Power applications resolve per play.
/// A nested first play gets its own scope. Enemy reactions and generated Status/Curse cards remain real.
/// </summary>
internal static class PippiReplayScope
{
    private sealed class Scope(CardModel card, int playIndex, bool isDupe)
    {
        internal CardModel Card { get; } = card;
        internal bool IsReplay { get; } = isDupe || playIndex > 0;
        internal bool EffectsFinished;
    }
    private static readonly AsyncLocal<Scope?> Current = new();
    private static readonly AsyncLocal<bool> DuringDeathRecovery = new();
    private static readonly MethodInfo SetPowerOwner = AccessTools.PropertySetter(typeof(PowerModel), nameof(PowerModel.Owner));

    internal static CardModel? RepeatedCard => Current.Value is { Card: var card, IsReplay: true, EffectsFinished: false } &&
        card.Owner.Character is Pippi && card.Pile?.Type == PileType.Play ? card : null;

    private static bool Suppress(Player player) =>
        RepeatedCard is { } card && ReferenceEquals(card.Owner, player);
    private static bool SuppressCombatResources(Player player) =>
        RepeatedCard is { Type: not (CardType.Power or CardType.Attack) } card && ReferenceEquals(card.Owner, player);

    private static bool SuppressPower(PowerModel power, Creature target, decimal amount, CardModel? source) =>
        RepeatedCard is { Type: not (CardType.Power or CardType.Attack) } card && source == card && ReferenceEquals(card.Owner, target.Player ?? target.PetOwner) &&
        power.Type != PowerType.Debuff && amount > 0;

    [HarmonyPatch(typeof(CardModel), nameof(CardModel.OnPlayWrapper))]
    private static class NativePlayScope
    {
        [HarmonyPriority(Priority.First)]
        private static void Prefix(CardModel __instance, out Scope? __state)
        {
            __state = Current.Value;
            Current.Value = new Scope(__instance, __instance.CurrentPlayIndex, __instance.IsDupe);
        }

        // The original async method captures its execution context before returning its Task.
        // Restore the caller immediately; retaining a global scope until task completion would
        // leak another player's card into concurrent multiplayer actions.
        private static void Postfix(Scope? __state) => Current.Value = __state;
        private static Exception? Finalizer(Exception? __exception, Scope? __state)
        {
            Current.Value = __state;
            return __exception;
        }
    }

    [HarmonyPatch(typeof(Hook), nameof(Hook.BeforeCardPlayed))]
    private static class CaptureNativeIteration
    {
        [HarmonyPriority(Priority.First)]
        private static void Prefix(CardPlay cardPlay) =>
            Current.Value = new Scope(cardPlay.Card, cardPlay.PlayIndex, cardPlay.Card.IsDupe);
    }

    [HarmonyPatch(typeof(Hook), nameof(Hook.AfterPreventingDeath))]
    private static class KeepEmergencyRecovery
    {
        [HarmonyPriority(Priority.First)]
        private static void Prefix(out bool __state)
        {
            __state = DuringDeathRecovery.Value;
            DuringDeathRecovery.Value = true;
        }
        private static void Postfix(bool __state) => DuringDeathRecovery.Value = __state;
        private static Exception? Finalizer(Exception? __exception, bool __state)
        {
            DuringDeathRecovery.Value = __state;
            return __exception;
        }
    }

    [HarmonyPatch(typeof(Hook), nameof(Hook.AfterCardPlayed))]
    private static class FinishNativeSeries
    {
        private static void Postfix(CardPlay cardPlay, ref Task __result)
        {
            if (cardPlay.IsLastInSeries && Current.Value is { } scope && scope.Card == cardPlay.Card)
                __result = FinishAfter(__result, scope);
        }

        private static async Task FinishAfter(Task previous, Scope scope)
        {
            await previous;
            // Post-play disposal/exhaust is one real event, not an additional replay effect.
            scope.EffectsFinished = true;
        }
    }

    [HarmonyPatch(typeof(CardPileCmd), nameof(CardPileCmd.Draw),
        [typeof(PlayerChoiceContext), typeof(decimal), typeof(Player), typeof(bool)])]
    private static class DrawOnce
    {
        [HarmonyPriority(Priority.First)]
        private static bool Prefix(Player player, ref Task<IEnumerable<CardModel>> __result)
        {
            if (!SuppressCombatResources(player)) return true;
            __result = Task.FromResult(Enumerable.Empty<CardModel>());
            return false;
        }
    }

    [HarmonyPatch]
    private static class EnergyAndStarsOnce
    {
        private static IEnumerable<MethodBase> TargetMethods() =>
            [AccessTools.Method(typeof(PlayerCmd), nameof(PlayerCmd.GainEnergy)),
             AccessTools.Method(typeof(PlayerCmd), nameof(PlayerCmd.GainStars))];
        private static bool Prefix(Player player, ref Task __result)
        {
            if (!SuppressCombatResources(player)) return true;
            __result = Task.CompletedTask;
            return false;
        }
    }

    [HarmonyPatch(typeof(PlayerCmd), nameof(PlayerCmd.GainGold))]
    private static class GoldOnce
    {
        private static bool Prefix(Player player, bool wasStolenBack, ref Task __result)
        {
            if (wasStolenBack || !Suppress(player)) return true;
            __result = Task.CompletedTask;
            return false;
        }
    }

    [HarmonyPatch(typeof(CreatureCmd), nameof(CreatureCmd.GainMaxHp))]
    private static class PermanentHealthOnce
    {
        private static bool Prefix(Creature creature, ref Task __result)
        {
            if (creature.Player is not { } player || !Suppress(player)) return true;
            __result = Task.CompletedTask;
            return false;
        }
    }

    [HarmonyPatch(typeof(CreatureCmd), nameof(CreatureCmd.Heal))]
    private static class HealingOnce
    {
        private static bool Prefix(Creature creature, ref Task __result)
        {
            var player = creature.Player ?? creature.PetOwner;
            if (DuringDeathRecovery.Value || player is null || !SuppressCombatResources(player)) return true;
            __result = Task.CompletedTask;
            return false;
        }
    }

    [HarmonyPatch(typeof(OrbCmd), nameof(OrbCmd.Channel),
        [typeof(PlayerChoiceContext), typeof(OrbModel), typeof(Player)])]
    private static class ChannelOnce
    {
        private static bool Prefix(Player player, ref Task __result)
        {
            if (!SuppressCombatResources(player)) return true;
            __result = Task.CompletedTask;
            return false;
        }
    }

    [HarmonyPatch(typeof(OrbCmd), nameof(OrbCmd.AddSlots))]
    private static class OrbSlotsOnce
    {
        private static bool Prefix(Player player, ref Task __result)
        {
            if (!SuppressCombatResources(player)) return true;
            __result = Task.CompletedTask;
            return false;
        }
    }

    [HarmonyPatch(typeof(OstyCmd), nameof(OstyCmd.Summon))]
    private static class SummonOnce
    {
        private static bool Prefix(Player summoner, ref Task<SummonResult> __result)
        {
            if (!SuppressCombatResources(summoner)) return true;
            __result = Task.FromResult(new SummonResult(summoner.Osty, 0));
            return false;
        }
    }

    [HarmonyPatch(typeof(ForgeCmd), nameof(ForgeCmd.Forge))]
    private static class ForgeOnce
    {
        private static bool Prefix(Player player, ref Task<IEnumerable<SovereignBlade>> __result)
        {
            if (!SuppressCombatResources(player)) return true;
            __result = Task.FromResult(Enumerable.Empty<SovereignBlade>());
            return false;
        }
    }

    [HarmonyPatch(typeof(PotionCmd), nameof(PotionCmd.TryToProcure),
        [typeof(PotionModel), typeof(Player), typeof(int)])]
    private static class PotionOnce
    {
        private static bool Prefix(PotionModel potion, Player player, ref Task<PotionProcureResult> __result)
        {
            if (!Suppress(player)) return true;
            __result = Task.FromResult(new PotionProcureResult
            { potion = potion, success = false, failureReason = PotionProcureFailureReason.NotAllowed });
            return false;
        }
    }

    [HarmonyPatch(typeof(CardCmd), nameof(CardCmd.Upgrade), [typeof(IEnumerable<CardModel>), typeof(CardPreviewStyle)])]
    private static class UpgradeOnce
    {
        private static void Prefix(ref IEnumerable<CardModel> cards)
        {
            if (RepeatedCard is not null)
                cards = cards.Where(card => !Suppress(card.Owner)).ToArray();
        }
    }

    [HarmonyPatch(typeof(CardCmd), nameof(CardCmd.Enchant), [typeof(EnchantmentModel), typeof(CardModel), typeof(decimal)])]
    private static class EnchantOnce
    {
        private static bool Prefix(CardModel card, ref EnchantmentModel? __result)
        {
            if (!Suppress(card.Owner)) return true;
            __result = null;
            return false;
        }
    }

    [HarmonyPatch(typeof(PowerCmd), nameof(PowerCmd.Apply),
        [typeof(PlayerChoiceContext), typeof(PowerModel), typeof(Creature), typeof(decimal),
         typeof(Creature), typeof(CardModel), typeof(bool)])]
    private static class NewBuffOnce
    {
        private static bool Prefix(PowerModel power, Creature target, decimal amount, CardModel? cardSource, ref Task __result)
        {
            if (!SuppressPower(power, target, amount, cardSource)) return true;
            // Apply<T> may return its freshly created model to the card. Give this inert model
            // its owner so caller metadata assignments remain safe, but never attach or apply it.
            if (power.IsMutable)
                SetPowerOwner.Invoke(power, [target]);
            __result = Task.CompletedTask;
            return false;
        }
    }

    [HarmonyPatch(typeof(PowerCmd), nameof(PowerCmd.ModifyAmount))]
    private static class BuffAmountOnce
    {
        private static bool Prefix(PowerModel power, decimal offset, CardModel? cardSource, ref Task<int> __result)
        {
            if (!SuppressPower(power, power.Owner, offset, cardSource)) return true;
            __result = Task.FromResult(power.Amount);
            return false;
        }
    }

    [HarmonyPatch(typeof(CardCmd), nameof(CardCmd.AutoPlay))]
    private static class AutomaticQueueOnce
    {
        private static bool Prefix(CardModel card, ref Task __result)
        {
            if (!Suppress(card.Owner)) return true;
            __result = Task.CompletedTask;
            return false;
        }
    }

    [HarmonyPatch(typeof(CardCmd), nameof(CardCmd.Exhaust))]
    private static class ExhaustCostOnce
    {
        private static bool Prefix(CardModel card, ref Task<CardPileAddResult?> __result)
        {
            // The original card's native post-play Exhaust must always happen.
            if (!Suppress(card.Owner) || RepeatedCard == card) return true;
            __result = Task.FromResult<CardPileAddResult?>(null);
            return false;
        }
    }

    [HarmonyPatch(typeof(CardPileCmd), nameof(CardPileCmd.AddGeneratedCardsToCombat))]
    private static class GeneratedEventsOnce
    {
        private static bool Prefix(IEnumerable<CardModel> cards, PileType newPileType, Player? creator,
            CardPilePosition position, ref Task<IReadOnlyList<CardPileAddResult>> __result)
        {
            if (RepeatedCard is null) return true;
            var original = cards.ToArray();
            var allowed = original.Where(card => !SuppressCombatResources(card.Owner) || card.Type is CardType.Status or CardType.Curse).ToArray();
            if (allowed.Length == original.Length) return true;
            __result = GenerateAllowed(original, allowed, newPileType, creator, position);
            return false;
        }

        private static async Task<IReadOnlyList<CardPileAddResult>> GenerateAllowed(CardModel[] original,
            CardModel[] allowed, PileType pile, Player? creator, CardPilePosition position)
        {
            var results = allowed.Length == 0 ? Array.Empty<CardPileAddResult>() :
                (await CardPileCmd.AddGeneratedCardsToCombat(allowed, pile, creator, position)).ToArray();
            var byCard = results.ToDictionary(result => result.cardAdded);
            return original.Select(card => byCard.TryGetValue(card, out var moved) ? moved :
                new CardPileAddResult { cardAdded = card, oldPile = card.Pile, targetPile = pile, success = false }).ToArray();
        }
    }

    [HarmonyPatch(typeof(CardPileCmd), nameof(CardPileCmd.Add),
        [typeof(IEnumerable<CardModel>), typeof(CardPile), typeof(CardPilePosition), typeof(AbstractModel), typeof(bool), typeof(bool)])]
    private static class GenerateAndRetrieveOnce
    {
        private static bool ShouldSuppress(CardModel card, CardPile pile) =>
            card.Type is not (CardType.Status or CardType.Curse) && pile.Type switch
            {
                PileType.Deck => Suppress(card.Owner),
                PileType.Hand => SuppressCombatResources(card.Owner),
                PileType.Draw or PileType.Discard when card.Pile is null => SuppressCombatResources(card.Owner),
                _ => false
            };

        private static bool Prefix(IEnumerable<CardModel> cards, CardPile newPile, CardPilePosition position,
            AbstractModel? clonedBy, bool skipVisuals, bool isChangingOwners,
            ref Task<IReadOnlyList<CardPileAddResult>> __result)
        {
            if (RepeatedCard is null) return true;
            var original = cards.ToArray();
            if (!original.Any(card => ShouldSuppress(card, newPile))) return true;
            __result = KeepAllowed(original, newPile, position, clonedBy, skipVisuals, isChangingOwners);
            return false;
        }

        private static async Task<IReadOnlyList<CardPileAddResult>> KeepAllowed(CardModel[] original, CardPile pile,
            CardPilePosition position, AbstractModel? clonedBy, bool skipVisuals, bool isChangingOwners)
        {
            var allowed = original.Where(card => !ShouldSuppress(card, pile)).ToArray();
            var results = allowed.Length == 0 ? Array.Empty<CardPileAddResult>() :
                (await CardPileCmd.Add(allowed, pile, position, clonedBy, skipVisuals, isChangingOwners)).ToArray();
            var byCard = results.ToDictionary(result => result.cardAdded);
            return original.Select(card => byCard.TryGetValue(card, out var moved) ? moved :
                new CardPileAddResult { cardAdded = card, oldPile = card.Pile, targetPile = pile.Type, success = false }).ToArray();
        }
    }
}
