using BaseLib.Utils;
using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;
using Pippi.PippiCode.Powers;
using PippiCharacter = Pippi.PippiCode.Character.Pippi;

namespace Pippi.PippiCode;

/// <summary>
/// Shared v0.4 rules. Combat state is keyed by the native PlayerCombatState, not by a
/// static player ID, so a new fight cannot inherit a previous fight's budgets.
/// </summary>
public static class PippiBalance
{
    internal sealed class CombatData
    {
        internal int PeakBpm = 150;
        internal int GuardTurn = -1;
        internal readonly HashSet<CardModel> GrowthGranted = [];
        internal readonly HashSet<(CardModel Card, string Reward)> OriginalClaims = [];
        internal readonly Dictionary<CardModel, NextPlayCost> Costs = [];
        internal bool OpeningGuardGranted;
        internal bool FirstBpmEnergyGranted;
        internal readonly HashSet<CardModel> RecoveredFromExhaust = [];
    }

    internal sealed class NextPlayCost(int expiresAfterTurn)
    {
        internal int ExpiresAfterTurn = expiresAfterTurn;
        internal int? SetCost;
        internal int Discount;
    }

    private static readonly SpireField<PlayerCombatState, CombatData> Data = new(() => new CombatData());

    internal static CombatData? For(Player player) =>
        player.PlayerCombatState is { } state ? Data[state] : null;

    public static int Chapter(Player player) => Math.Clamp(player.RunState.CurrentActIndex, 0, 2);
    public static int PeakBpm(Player player) => For(player)?.PeakBpm ?? 150;
    public static int PeakTier(Player player) => Character.LightMode.For(player) ? 0 : Character.PippiBalanceRules.GrowthTier(PeakBpm(player));
    public static int Growth(Player player) => Character.LightMode.For(player) ? 0 : Character.PippiBalanceRules.Growth(Chapter(player), PeakBpm(player));

    public static void NoteBpmPeak(Player player, int bpm)
    {
        if (For(player) is not { } data)
            return;
        int oldTier = Character.PippiBalanceRules.GrowthTier(data.PeakBpm);
        data.PeakBpm = Math.Max(data.PeakBpm, Math.Clamp(bpm, 150, BpmPower.Cap(player.Creature)));
        if (Character.PippiBalanceRules.GrowthTier(data.PeakBpm) != oldTier)
            player.Creature.GetPower<RhythmPower>()?.RefreshDisplay();
    }

    public static bool FirstResolution(CardPlay play) => play.IsFirstInSeries && !play.Card.IsDupe;
    public static bool IsManual(CardPlay play) => !play.IsAutoPlay && FirstResolution(play);

    /// <summary>
    /// Native CloneOf links survive combat copies, while DeckVersion ties the combat
    /// instance to its persistent original. Never infer identity from a card type:
    /// two separately acquired copies must remain two separate cards.
    /// </summary>
    public static CardModel OriginalCard(CardModel card)
    {
        var seen = new HashSet<CardModel>();
        while (seen.Add(card))
        {
            var parent = card.CloneOf ?? card.DeckVersion;
            if (parent is null || ReferenceEquals(parent, card))
                break;
            card = parent;
        }
        return card;
    }

    public static bool TryClaimOriginal(CardModel card, string rewardKey) =>
        !card.IsCanonical && card.Owner is { } player && For(player) is { } data &&
        data.OriginalClaims.Add((OriginalCard(card), rewardKey));

    private static void EnsureGuardTurn(Player player, CombatData data)
    {
        int turn = player.PlayerCombatState!.TurnNumber;
        if (data.GuardTurn == turn)
            return;
        data.GuardTurn = turn;
        data.GrowthGranted.Clear();
    }

    public static int AvailableGrowth(CardModel card, bool halfGrowth = false)
    {
        if (card.IsCanonical || card.Owner is not { } player)
            return 0;
        int growth = Growth(player);
        if (card.IsDupe)
            return 0;
        if (For(player) is { } data)
        {
            if (data.GuardTurn == player.PlayerCombatState!.TurnNumber &&
                data.GrowthGranted.Contains(OriginalCard(card)))
                return 0;
        }
        return halfGrowth ? growth / 2 : growth;
    }

    /// <summary>
    /// baseBlock excludes Dexterity. Add G before the native block pipeline so it is
    /// affected by Frail and enchantments exactly once. Further segments/replays retain
    /// native Dexterity but cannot claim G again. Auto-play's first resolution is eligible.
    /// </summary>
    public static Task GainGrowthBlock(PlayerChoiceContext context, CardPlay play,
        decimal baseBlock, bool halfGrowth = false)
    {
        decimal growth = 0;
        if (FirstResolution(play) && baseBlock > 0 && For(play.Player) is { } data)
        {
            EnsureGuardTurn(play.Player, data);
            if (data.GrowthGranted.Add(OriginalCard(play.Card)))
                growth = halfGrowth ? Growth(play.Player) / 2 : Growth(play.Player);
        }
        return CreatureCmd.GainBlock(play.Player.Creature, baseBlock + growth,
            ValueProp.Move, play);
    }

    private static NextPlayCost? PrepareCost(CardModel card)
    {
        if (card.IsCanonical || card.Owner is not { } player || For(player) is not { } data ||
            player.PlayerCombatState is not { } state)
            return null;
        // A reward during the enemy/end phase must survive until a usable manual window.
        bool nextTurn = player.Creature.CombatState?.CurrentSide == CombatSide.Enemy ||
            state.Phase is PlayerTurnPhase.End or PlayerTurnPhase.AutoPostPlay;
        int expires = state.TurnNumber + (nextTurn ? 1 : 0);
        var key = OriginalCard(card);
        if (!data.Costs.TryGetValue(key, out var permit) || permit.ExpiresAfterTurn < state.TurnNumber)
            data.Costs[key] = permit = new NextPlayCost(expires);
        permit.ExpiresAfterTurn = Math.Max(permit.ExpiresAfterTurn, expires);
        return permit;
    }

    public static void GrantNextPlayDiscount(CardModel card, int amount)
    {
        if (amount > 0 && PrepareCost(card) is { } permit)
            permit.Discount += amount;
        RefreshRelatedCosts(card);
    }

    public static void GrantNextPlayFree(CardModel card) => GrantNextPlayCost(card, 0);

    public static void GrantNextPlayCost(CardModel card, int cost)
    {
        if (PrepareCost(card) is { } permit)
        {
            permit.SetCost = Math.Max(0, cost);
            permit.Discount = 0;
        }
        RefreshRelatedCosts(card);
    }

    public static bool TryGetNextPlayCost(CardModel card, out int cost)
    {
        cost = 0;
        var permit = GetPermit(card);
        int? fixedCost = permit?.SetCost ?? RerolledXCost(card);
        if (fixedCost is not { } value)
            return false;
        cost = Math.Max(0, value - (permit?.Discount ?? 0));
        return true;
    }

    private static int? RerolledXCost(CardModel card) =>
        card.IsMutable && card.EnergyCost.CostsX && card.Owner?.Creature.GetPower<PpReworkPower>() is { } rework &&
        rework.TryGetXCost(card, out int cost) ? cost : null;

    private static NextPlayCost? GetPermit(CardModel card)
    {
        if (card.IsCanonical || card.Owner is not { } player || For(player) is not { } data ||
            player.PlayerCombatState is not { } state ||
            !data.Costs.TryGetValue(OriginalCard(card), out var permit) ||
            permit.ExpiresAfterTurn < state.TurnNumber)
            return null;
        return permit;
    }

    public static decimal ApplyNextPlayCost(CardModel card, decimal originalCost)
    {
        // Unplayable cards stay that way. Explicit rerolls may also raise a zero cost.
        // X is handled through the
        // real amount-to-spend path, with its actual available energy as originalCost.
        if (originalCost < 0)
            return originalCost;
        var permit = GetPermit(card);
        decimal cost = permit?.SetCost ?? RerolledXCost(card) ?? originalCost;
        return Math.Max(0, cost - (permit?.Discount ?? 0));
    }

    private static void ConsumeNextPlayCost(CardPlay play)
    {
        if (!IsManual(play) || For(play.Player) is not { } data)
            return;
        if (data.Costs.Remove(OriginalCard(play.Card)))
            RefreshRelatedCosts(play.Card);
    }

    private static void RefreshRelatedCosts(CardModel card)
    {
        if (card.IsCanonical || card.Owner?.PlayerCombatState is not { } state)
            return;
        var original = OriginalCard(card);
        foreach (var related in state.AllCards.Where(c => ReferenceEquals(OriginalCard(c), original)).ToList())
            related.InvokeEnergyCostChanged();
    }

    [HarmonyPatch(typeof(Hook), nameof(Hook.ModifyEnergyCostInCombat))]
    private static class TemporaryCostInput
    {
        private static void Prefix(CardModel card, ref decimal originalCost) =>
            originalCost = ApplyNextPlayCost(card, originalCost);
    }

    [HarmonyPatch(typeof(Hook), nameof(Hook.BeforeCardPlayed))]
    private static class ConsumeCostAfterNativePayment
    {
        private static void Prefix(CardPlay cardPlay) => ConsumeNextPlayCost(cardPlay);
    }

    [HarmonyPatch(typeof(Hook), nameof(Hook.AfterSideTurnEnd))]
    private static class ExpireTemporaryCosts
    {
        private static void Postfix(CombatSide side, IEnumerable<Creature> participants, ref Task __result)
        {
            if (side == CombatSide.Player)
                __result = After(__result, participants.ToArray());
        }

        private static async Task After(Task previous, IEnumerable<Creature> participants)
        {
            await previous;
            foreach (var creature in participants)
            {
                if (creature.Player is not { } player || player.PlayerCombatState is not { } state ||
                    For(player) is not { } data)
                    continue;
                var expired = data.Costs.Where(p => p.Value.ExpiresAfterTurn <= state.TurnNumber)
                    .Select(p => p.Key).ToArray();
                foreach (var card in expired)
                    data.Costs.Remove(card);
                if (expired.Length > 0)
                    foreach (var card in state.AllCards.ToList())
                        card.InvokeEnergyCostChanged();
            }
        }
    }

    [HarmonyPatch(typeof(Hook), nameof(Hook.ModifyHandDraw))]
    private static class ChapterDraw
    {
        private static void Prefix(Player player, ref decimal originalCardCount)
        {
            if (player.Character is PippiCharacter && !Character.LightMode.For(player))
                originalCardCount += Chapter(player);
        }
    }

    [HarmonyPatch(typeof(Hook), nameof(Hook.AfterBlockCleared))]
    private static class OpeningGuard
    {
        private static void Postfix(Creature creature, ref Task __result)
        {
            if (creature.Player is { Character: PippiCharacter } player &&
                player.PlayerCombatState is { TurnNumber: 1 } && For(player) is { OpeningGuardGranted: false })
                __result = Grant(__result, player);
        }

        private static async Task Grant(Task previous, Player player)
        {
            await previous;
            if (For(player) is not { OpeningGuardGranted: false } data || player.Creature.IsDead)
                return;
            data.OpeningGuardGranted = true;
            await CreatureCmd.GainBlock(player.Creature, Character.LightMode.For(player) ? 4 : 8 * (Chapter(player) + 1),
                ValueProp.Unpowered, null, fast: true);
        }
    }
}
