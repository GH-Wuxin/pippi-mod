using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using Pippi.PippiCode.Cards;
using Pippi.PippiCode.Character;
using Pippi.PippiCode.Powers;

namespace Pippi.PippiCode.Act4;

public sealed partial class Ppy
{
    // One entry per physical card, including contributions from all its replays.
    // Keeping the original object preserves upgrades, enchantments and deck links.
    private sealed class Recording(CardModel card)
    {
        public readonly CardModel Card = card;
        public readonly bool NewContract = card is BlueZenith { AlreadyClaimed: false };
        public readonly Dictionary<PowerModel, int> Effects = [];
        public readonly Dictionary<CardModel, int> Replays = [];
    }

    private sealed class Tape
    {
        public int Plays;
        public bool CuePending;
        public readonly Stack<Recording> History = [];
        public readonly Dictionary<CardModel, Recording> Active = [];
        public readonly List<Recording> Pending = [];
    }

    private Dictionary<Player, Tape> _tapes = [];
    internal int Progress(Player player) => _tapes.GetValueOrDefault(player)?.Plays ?? 0;

    internal void StartRecording(CardPlay play)
    {
        if (Phase > 1 || BanchoBan.Blocks(play.Player, 2)) return;
        if (!_tapes.TryGetValue(play.Player, out var tape))
            _tapes[play.Player] = tape = new Tape();
        if (play.IsFirstInSeries && play.Card.Type == CardType.Power)
        {
            var entry = new Recording(play.Card);
            tape.History.Push(entry);
            tape.Active[play.Card] = entry;
        }

        if (Rising || Creature.GetPower<PpyRewindPower>() is not { } rewind) return;
        bool trigger = ++tape.Plays == 5;
        if (trigger)
        {
            tape.Plays = 0;
            tape.CuePending = true;
            if (tape.History.TryPop(out var entry)) tape.Pending.Add(entry);
        }
        rewind.Step();
        if (LocalContext.IsMe(play.Player))
            PpyPresentation.Cue(this, "rewind_step", trigger ? 5 : tape.Plays);
    }

    internal void RecordEffect(CardModel source, PowerModel power, int amount)
    {
        if (amount == 0 || power.Owner != source.Owner.Creature || power is BpmPower or ComboPower ||
            !_tapes.TryGetValue(source.Owner, out var tape) || !tape.Active.TryGetValue(source, out var entry))
            return;
        entry.Effects[power] = entry.Effects.GetValueOrDefault(power) + amount;
    }

    internal void RecordReplay(CardModel source, CardModel recipient, int amount)
    {
        if (_tapes.TryGetValue(source.Owner, out var tape) && tape.Active.TryGetValue(source, out var entry))
            entry.Replays[recipient] = entry.Replays.GetValueOrDefault(recipient) + amount;
    }

    internal async Task FinishRecording(PlayerChoiceContext context, CardPlay play)
    {
        if (!_tapes.TryGetValue(play.Player, out var tape)) return;
        if (play.IsLastInSeries) tape.Active.Remove(play.Card);
        if (!play.IsLastInSeries || play.Player.Creature.IsDead) return;
        if (tape.CuePending)
        {
            tape.CuePending = false;
            if (LocalContext.IsMe(play.Player) && Creature.HasPower<PpyRewindPower>())
                PpyPresentation.Cue(this, "rewind", tape.Plays);
        }
        if (tape.Pending.Count == 0) return;
        // Nested autoplay can reach five while its parent Power is still resolving.
        foreach (var entry in tape.Pending.ToArray())
        {
            var card = entry.Card;
            if (tape.Active.ContainsKey(card) || !tape.Pending.Remove(entry)) continue;
            foreach (var (other, extra) in entry.Replays)
                other.BaseReplayCount = Math.Max(0, other.BaseReplayCount - extra);
            // Both rewards also have pending bookkeeping outside the power bar.
            // Never cancel a contract that was already active on entering combat.
            if (card is PerfectMod && entry.Effects.Keys.Any(p => p is PerfectModPower))
                PippiFight.For(play.Player.Creature)?.WithdrawPerfectReward(card);
            if (entry.NewContract && card is BlueZenith zenith && entry.Effects.Keys.Any(p => p is BlueZenithPower))
                zenith.WithdrawPendingContract();

            bool shown = false;
            foreach (var (power, amount) in entry.Effects)
            {
                if (!play.Player.Creature.Powers.Contains(power) || power.Amount <= 0) continue;
                if (!shown) PpyPresentation.Lift(this, power, false);
                shown = true;
                if (amount >= power.Amount) await PowerCmd.Remove(power);
                else await PowerCmd.ModifyAmount(context, power, -amount, null, null);
            }

            if (card.Pile?.Type == PileType.Hand || !CombatState.ContainsCard(card)) continue;
            if (card.HasBeenRemovedFromState)
            {
                card.EndOfTurnCleanup();
                card.HasBeenRemovedFromState = false;
            }
            await CardPileCmd.Add(card, PileType.Hand);
        }
    }
}
