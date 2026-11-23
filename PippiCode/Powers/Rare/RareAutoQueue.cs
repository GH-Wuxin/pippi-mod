using BaseLib.Utils;
using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models;
using Pippi.PippiCode.Character;
using Pippi.PippiCode.Difficulty;

namespace Pippi.PippiCode.Powers;

/// <summary>A bounded root queue. Nested automatic effects cannot enqueue another automatic play.</summary>
internal sealed class RareAutoQueue : IDisposable
{
    private static readonly SpireField<ICombatState, Dictionary<Player, RareAutoQueue>> Active = new(() => []);
    private readonly ICombatState _combat;
    private readonly Player _player;
    private readonly HashSet<CardModel> _snapshot;
    private readonly HashSet<CardModel> _played = new(ReferenceEqualityComparer.Instance);
    private int _remaining;
    private CardModel? _authorized;

    private RareAutoQueue(CardPlay root, IEnumerable<CardModel> snapshot, int limit)
    {
        _combat = root.Player.Creature.CombatState!;
        _player = root.Player;
        _snapshot = new HashSet<CardModel>(snapshot, ReferenceEqualityComparer.Instance);
        _remaining = limit;
    }

    internal static RareAutoQueue? Start(CardPlay root, IEnumerable<CardModel> snapshot, int limit)
    {
        if (!PippiBalance.IsManual(root) || root.Player.Creature.CombatState is not { } state ||
            Active[state]!.ContainsKey(root.Player))
            return null;
        var queue = new RareAutoQueue(root, snapshot, limit);
        Active[state]![root.Player] = queue;
        return queue;
    }

    internal async Task<bool> Play(CardModel card, Func<Task> play)
    {
        if (_remaining <= 0 || HiddenCombat.Remaining(_player) == 0 || !_snapshot.Contains(card) ||
            !_played.Add(PippiBalance.OriginalCard(card)))
            return false;
        _remaining--;
        _authorized = card;
        try
        {
            await play();
            return true;
        }
        finally
        {
            _authorized = null;
        }
    }

    public void Dispose()
    {
        if (Active[_combat]!.GetValueOrDefault(_player) == this)
            Active[_combat]!.Remove(_player);
    }

    [HarmonyPatch(typeof(CardCmd), nameof(CardCmd.AutoPlay))]
    private static class RejectNestedAutomaticPlay
    {
        private static bool Prefix(CardModel card, ref Task __result)
        {
            if (card.Owner.Creature.CombatState is not { } state ||
                !Active[state]!.TryGetValue(card.Owner, out var queue))
                return true;
            if (queue._authorized == card)
            {
                queue._authorized = null;
                return true;
            }
            __result = Task.CompletedTask;
            return false;
        }
    }
}
