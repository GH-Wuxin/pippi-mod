using Godot;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Nodes.Vfx;
using Pippi.PippiCode.Cards;
using Pippi.PippiCode.Character;
using Pippi.PippiCode.Powers;
using Pippi.PippiCode.Relics;
using PippiCharacter = Pippi.PippiCode.Character.Pippi;

namespace Pippi.PippiCode.Act4;

// Per encounter, including all four health bars. No combat RNG, network actions,
// or rewards depend on a line. Only the existing farewell waits for speech.
internal sealed class PpyBanter(Ppy boss)
{
    private readonly HashSet<string> _said = [];
    private readonly HashSet<Player> _startedAtOne = [];
    private readonly Dictionary<Player,(int Turn, int Count)> _plays = [];
    private readonly Queue<(Creature Speaker, string Key, double Duration, double Gap)> _pending = [];
    private readonly Stack<CardModel> _auto = new();
    private readonly List<NSpeechBubbleVfx> _bubbles = [];
    private bool _playing;
    private bool _finished;
    private bool _lostHp;
    internal bool Heavy { get; set; }

    internal static PpyBanter? For(Creature creature) =>
        creature.CombatState is { Encounter: PpyEncounter } combat
            ? combat.Enemies.Select(e => e.Monster).OfType<Ppy>().FirstOrDefault()?.Banter : null;

    private IEnumerable<Player> Pippis =>
        boss.Creature.CombatState!.Players.Where(p => p.Character is PippiCharacter);

    internal void Start()
    {
        foreach (var player in Pippis)
            if (player.Creature.CurrentHp == 1) _startedAtOne.Add(player);
    }

    internal void LostHp() => _lostHp = true;

    internal async Task FromAuto(CardModel card, Func<Task> play)
    {
        _auto.Push(card);
        try { await play(); }
        finally { _auto.Pop(); }
    }

    internal void Played(CardModel card)
    {
        var player = card.Owner;
        if (card is AutoMod) Once("AUTO");
        if (player.PlayerCombatState is not { } state) return;
        int turn = state.TurnNumber;
        int count = _plays.TryGetValue(player, out var last) && last.Turn == turn ? last.Count + 1 : 1;
        _plays[player] = (turn, count);
        if (count == 50) Once("FIFTY");
        if (count == 100) Once("HUNDRED");
    }

    internal void Banned() => Once("BAN", Pippis.FirstOrDefault()?.Creature);
    internal void Pried() => Once("PRY");
    internal void Combo() => Once("COMBO");
    internal void HitPlayer(Creature target, DamageResult result)
    {
        if (!Heavy || target.Player == null || result.Receiver != target || result.IntendedHpLoss <= 0) return;
        if (result.UnblockedDamage == 0 && target.HasPower<UnforgivingShellPower>() && !LightMode.For(target.Player))
            Once("SHELL");
        else if (result.UnblockedDamage == 1 && target.HasPower<IntangiblePower>())
            Once("INTANGIBLE");
    }

    internal void Meet(Creature pippi)
    {
        Enqueue(boss.Creature, "FOUND", 2.6, 1.2);
        Enqueue(pippi, "WHERE", 2.5, 1.6);
        Enqueue(boss.Creature, "SILENCE", 1.7, 1.8);
    }

    private void Once(string key, Creature? speaker = null)
    {
        if (_finished || !_said.Add(key)) return;
        Enqueue(speaker ?? boss.Creature, "BANTER." + key, 2.1, 2.3);
    }

    private void Enqueue(Creature speaker, string key, double duration, double gap)
    {
        if (_finished || boss.Creature.GetCreatureNode() is not { } node) return;
        _pending.Enqueue((speaker,key,duration,gap));
        if (_playing) return;
        _playing = true;
        TaskHelper.RunSafely(Drain(node));
    }

    private async Task Drain(Node node)
    {
        try
        {
            if (_pending.Peek().Key == "FOUND")
                await node.ToSignal(node.GetTree().CreateTimer(.5), SceneTreeTimer.SignalName.Timeout);
            while (!_finished && GodotObject.IsInstanceValid(node) && node.IsInsideTree() &&
                   _pending.TryDequeue(out var line))
            {
                _bubbles.RemoveAll(b => !GodotObject.IsInstanceValid(b) || !b.IsInsideTree());
                if (PpyDialogue.Say(line.Speaker, line.Key, line.Duration) is { } bubble)
                    _bubbles.Add(bubble);
                await node.ToSignal(node.GetTree().CreateTimer(line.Gap), SceneTreeTimer.SignalName.Timeout);
            }
        }
        finally { _playing = false; }
    }

    internal (Creature? Speaker, string Ending) Finish(CardModel? source)
    {
        _finished = true;
        _pending.Clear();
        foreach (var bubble in _bubbles)
            if (GodotObject.IsInstanceValid(bubble) && bubble.IsInsideTree())
                TaskHelper.RunSafely(bubble.AnimOut());
        _bubbles.Clear();

        var players = Pippis.ToArray();
        var lead = players.FirstOrDefault();
        if (lead == null) return (null, "DEFAULT");
        if (!_lostHp && players.FirstOrDefault(_startedAtOne.Contains) is { } one)
            return (one.Creature, "ONE");
        if (players.FirstOrDefault(p => PippiFight.For(p.Creature)?.Combo == 727) is { } wysi)
            return (wysi.Creature, "WYSI");
        if (!_lostHp && boss.Whitecar) return (lead.Creature, "WHITE");
        if (source != null && _auto.Contains(source)) return (lead.Creature, "AUTO");
        if (!_lostHp) return (lead.Creature, "CLEAN");
        if (players.FirstOrDefault(Peppy.Active) is { } peppy) return (peppy.Creature, "PEPPY");
        return (lead.Creature, "DEFAULT");
    }
}
