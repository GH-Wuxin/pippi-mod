using BaseLib.Utils;
using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.Models.Powers;

namespace Pippi.PippiCode.Powers;

/// <summary>Limits live on the combat/player, never on a copyable card or power instance.</summary>
internal sealed class RareCombatState
{
    private static readonly SpireField<ICombatState, Dictionary<Player, RareCombatState>> States = new(() => []);
    private static readonly SpireField<ICombatState, Dictionary<Creature, int>> TemporaryStrength = new(() => []);
    private readonly Dictionary<string, TurnBudget> _budgets = [];
    internal bool GalaxyUsed;
    internal int? HiddenStartedOn;
    internal int HiddenLastGrant = -1;
    internal bool RecoveryStarted;
    internal int RecoveryStartedOn;
    internal int RecoveryTurnsLeft;
    internal int RecoverySpent;
    internal int RecoveryLastTurn = -1;
    internal int RecoveryTier;

    internal static RareCombatState For(Player player)
    {
        var state = player.Creature.CombatState ?? throw new InvalidOperationException("Rare effect outside combat.");
        if (!States[state]!.TryGetValue(player, out var data))
            States[state]![player] = data = new RareCombatState();
        return data;
    }

    internal bool SpendTurn(Player player, string key, int limit, CardPlay? play = null, int amount = 1)
    {
        int turn = player.PlayerCombatState!.TurnNumber;
        if (!_budgets.TryGetValue(key, out var budget) || budget.Turn != turn)
            _budgets[key] = budget = new TurnBudget(turn);
        if (play is not null && !budget.Plays.Add(play))
            return false;
        if (budget.Spent + amount > limit)
            return false;
        budget.Spent += amount;
        return true;
    }

    internal int Remaining(Player player, string key, int limit)
    {
        int turn = player.PlayerCombatState!.TurnNumber;
        return Math.Max(0, limit - (_budgets.TryGetValue(key, out var budget) && budget.Turn == turn ? budget.Spent : 0));
    }

    internal static void RecordTemporaryStrength(Creature target, int actualLoss)
    {
        if (actualLoss <= 0 || target.CombatState is not { } state)
            return;
        var pending = TemporaryStrength[state]!;
        pending[target] = pending.GetValueOrDefault(target) + actualLoss;
    }

    private sealed class TurnBudget(int turn)
    {
        internal int Turn { get; } = turn;
        internal int Spent;
        internal HashSet<CardPlay> Plays { get; } = new(ReferenceEqualityComparer.Instance);
    }

    [HarmonyPatch(typeof(Hook), nameof(Hook.AfterSideTurnEnd))]
    private static class RestoreTemporaryStrength
    {
        private static void Postfix(ICombatState combatState, CombatSide side,
            IEnumerable<Creature> participants, ref Task __result)
        {
            if (side == CombatSide.Enemy && TemporaryStrength[combatState]!.Count > 0)
                __result = Restore(__result, combatState, participants.ToArray());
        }

        private static async Task Restore(Task turnEnd, ICombatState state, IEnumerable<Creature> participants)
        {
            await turnEnd;
            foreach (var creature in participants)
            {
                if (!TemporaryStrength[state]!.Remove(creature, out int amount) || !creature.IsAlive)
                    continue;
                // Record only the actual negative Strength application. Artifact-blocked losses never enter this ledger.
                await PowerCmd.Apply<StrengthPower>(new ThrowingPlayerChoiceContext(), creature, amount, null, null);
            }
        }
    }
}
