using System.Runtime.CompilerServices;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Models;
using Pippi.PippiCode.Character;

namespace Pippi.PippiCode.Powers;

/// <summary>Player-owned counters survive replay, copies and adding another power instance.</summary>
internal static class CommonCardBudget
{
    private sealed class Counters
    {
        internal int TurnNumber = -1;
        internal readonly Dictionary<string, int> Turn = [];
        internal readonly Dictionary<string, int> Battle = [];
    }

    private static readonly ConditionalWeakTable<PippiFight, Counters> States = new();

    private static Counters? For(Creature owner)
    {
        if (PippiFight.For(owner) is not { } fight || owner.CombatState is not { } combat)
            return null;
        var counters = States.GetValue(fight, _ => new Counters());
        int turn = owner.Player?.PlayerCombatState?.TurnNumber ?? combat.RoundNumber;
        if (counters.TurnNumber != turn)
        {
            counters.TurnNumber = turn;
            counters.Turn.Clear();
        }
        return counters;
    }

    internal static bool TryUseTurn(Creature owner, string key, int limit) =>
        For(owner) is { } counters && Take(counters.Turn, key, limit);

    internal static bool TryUseBattle(Creature owner, string key, int limit) =>
        For(owner) is { } counters && Take(counters.Battle, key, limit);

    private static bool Take(Dictionary<string, int> counters, string key, int limit)
    {
        int used = counters.GetValueOrDefault(key);
        if (used >= limit)
            return false;
        counters[key] = used + 1;
        return true;
    }

    internal static bool IsBest<T>(T power) where T : PowerModel =>
        ReferenceEquals(power.Owner.Powers.OfType<T>().OrderByDescending(p => p.Amount).FirstOrDefault(), power);
}
