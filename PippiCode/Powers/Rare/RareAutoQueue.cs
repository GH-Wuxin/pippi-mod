using Pippi.PippiCode.Character;
using BaseLib.Utils;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.Models;
using Pippi.PippiCode.Difficulty;

namespace Pippi.PippiCode.Powers;

/// <summary>Auto-play effects share the list of already played card instances within a chain.</summary>
internal sealed class RareAutoQueue : IDisposable
{
    private static readonly SpireField<ICombatState, Dictionary<Player, HashSet<CardModel>>> Active = new(() => []);
    private readonly ICombatState _combat;
    private readonly Player _player;
    private readonly CardPlay _root;
    private readonly HashSet<CardModel> _snapshot;
    private readonly HashSet<CardModel> _played;
    private readonly bool _isRoot;
    private int _remaining;

    private RareAutoQueue(CardPlay root, ICombatState combat, IEnumerable<CardModel> snapshot, int limit)
    {
        _combat = combat;
        _root = root;
        _player = root.Player;
        _snapshot = new HashSet<CardModel>(snapshot, ReferenceEqualityComparer.Instance);
        _remaining = limit;
        var chains = Active[combat]!;
        _isRoot = !chains.TryGetValue(_player, out var played);
        if (_isRoot)
            chains[_player] = played = new HashSet<CardModel>(ReferenceEqualityComparer.Instance);
        _played = played!;
        _played.Add(root.Card);
    }

    internal static RareAutoQueue? Start(CardPlay root, IEnumerable<CardModel> snapshot, int limit) =>
        limit > 0 && root.Player.Creature.CombatState is { } state &&
        (!LightMode.For(root.Player) || !Active[state]!.ContainsKey(root.Player))
            ? new RareAutoQueue(root, state, snapshot, limit)
            : null;

    internal async Task<bool> Play(CardModel card, Func<Task> play)
    {
        if (_remaining <= 0 || HiddenCombat.Remaining(_player) == 0 || !_snapshot.Contains(card) ||
            _played.Contains(card) || card.Pile?.Type is not (PileType.Hand or PileType.Draw or PileType.Discard or PileType.Exhaust) ||
            card.Keywords.Contains(CardKeyword.Unplayable) || !Hook.ShouldPlay(_combat, card, out _, AutoPlayType.Default))
            return false;
        _played.Add(card);
        _remaining--;
        using var presentation = PippiSkillDisplay.TrackQueue(_root, card);
        await play();
        return true;
    }

    public void Dispose()
    {
        if (_isRoot)
            Active[_combat]!.Remove(_player);
    }
}
