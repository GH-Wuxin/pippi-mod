using System.Reflection;
using System.Runtime.CompilerServices;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.TestSupport;
using Pippi.PippiCode.Cards;
using Pippi.PippiCode.Powers;

namespace Pippi.PippiCode.Character;

internal enum SkillStyle
{
    Defend = 1, HandSpeed, Warmup, SpeedChange, Replay, Miss, Stack, BoxSelect, PenDefense, Flow, BonusPp, LowAr, BreakSection, DeleteBeatmap,
    Bookmark, Doubletap, EzPower, SongSelect, Collection, Salvage, SkipIntro, CampOvertime, Hit300, CycleHit, SaveMe,
    DoubleTime, Relax, Auto, Furioso, Community, Cinema, NoFail, ScoreV2, Disco, MyLove, Sidetracked, Tsukinami, Unforgiving
}

internal enum SkillCue { Guard = 1, Tempo, Draw, Select, Exhaust, Queue, Effect, Heal, Pay, Rescue }

internal sealed class PippiSkillDisplay
{
    private const string ScenePath = MainFile.ResPath + "/scenes/vfx/pippi_skill_stage.tscn";
    private static readonly AsyncLocal<PippiSkillDisplay?> Current = new();
    private static readonly AsyncLocal<QueuedPlay?> Queue = new();
    private static readonly ConditionalWeakTable<PowerModel, object> MarkedPowers = new();
    private static readonly Dictionary<Type, SkillStyle> Styles = new()
    {
        [typeof(DefendPippi)] = SkillStyle.Defend,
        [typeof(HandSpeed)] = SkillStyle.HandSpeed,
        [typeof(Warmup)] = SkillStyle.Warmup,
        [typeof(SpeedChange)] = SkillStyle.SpeedChange,
        [typeof(Replay)] = SkillStyle.Replay,
        [typeof(Miss)] = SkillStyle.Miss,
        [typeof(Stack)] = SkillStyle.Stack,
        [typeof(BoxSelect)] = SkillStyle.BoxSelect,
        [typeof(PenDefense)] = SkillStyle.PenDefense,
        [typeof(Flow)] = SkillStyle.Flow,
        [typeof(BonusPp)] = SkillStyle.BonusPp,
        [typeof(LowAr)] = SkillStyle.LowAr,
        [typeof(BreakSection)] = SkillStyle.BreakSection,
        [typeof(DeleteBeatmap)] = SkillStyle.DeleteBeatmap,
        [typeof(Bookmark)] = SkillStyle.Bookmark,
        [typeof(Doubletap)] = SkillStyle.Doubletap,
        [typeof(EzPower)] = SkillStyle.EzPower,
        [typeof(SongSelect)] = SkillStyle.SongSelect,
        [typeof(AddToCollection)] = SkillStyle.Collection,
        [typeof(SalvageCombo)] = SkillStyle.Salvage,
        [typeof(SkipIntro)] = SkillStyle.SkipIntro,
        [typeof(CampOvertime)] = SkillStyle.CampOvertime,
        [typeof(HitThreeHundred)] = SkillStyle.Hit300,
        [typeof(CycleHit)] = SkillStyle.CycleHit,
        [typeof(SaveMe)] = SkillStyle.SaveMe,
        [typeof(DoubleTimeMod)] = SkillStyle.DoubleTime,
        [typeof(RelaxMod)] = SkillStyle.Relax,
        [typeof(AutoMod)] = SkillStyle.Auto,
        [typeof(FuriosoMelodia)] = SkillStyle.Furioso,
        [typeof(CommunityRhythmGame)] = SkillStyle.Community,
        [typeof(CinemaMod)] = SkillStyle.Cinema,
        [typeof(NoFailMod)] = SkillStyle.NoFail,
        [typeof(ScoreV2Mod)] = SkillStyle.ScoreV2,
        [typeof(DiscoPrince)] = SkillStyle.Disco,
        [typeof(MyLove)] = SkillStyle.MyLove,
        [typeof(SidetrackedDay)] = SkillStyle.Sidetracked,
        [typeof(Tsukinami)] = SkillStyle.Tsukinami,
        [typeof(TheUnforgiving)] = SkillStyle.Unforgiving,
    };

    private readonly PippiSkillDisplay? _parent;
    private readonly CardPlay _play;
    private readonly Node2D _body;
    private readonly Node2D _stage;
    private readonly int _motion;
    private readonly int _hp;
    private bool _finished;

    private PippiSkillDisplay(CardPlay play, SkillStyle style, Node2D body, Node2D stage)
    {
        _play = play;
        Style = style;
        _body = body;
        _stage = stage;
        _hp = play.Player.Creature.CurrentHp;
        _parent = Current.Value;
        var creature = play.Player.Creature.GetCreatureNode()!;
        _motion = body.Call("begin_skill", (int)style).AsInt32();
        stage.Call("begin", (int)style, body, creature.VfxSpawnPosition);
        Current.Value = this;
    }

    private SkillStyle Style { get; }
    private Creature Owner => _play.Player.Creature;

    internal static bool Supports(CardPlay play) => Styles.ContainsKey(play.Card.GetType()) && ResourceLoader.Exists(ScenePath) &&
        play.Player.Creature.GetCreatureNode()?.Body is Node2D body && body.HasMethod("begin_skill");

    internal static bool Holding(Node2D? body) => body is not null && body.HasMethod("is_skill_active") &&
        body.Call("is_skill_active").AsBool();

    private static PippiSkillDisplay? Begin(CardPlay play)
    {
        var actor = play.Player.Creature;
        return actor.Player?.Character is Pippi && !actor.IsDead &&
            Styles.TryGetValue(play.Card.GetType(), out var style) &&
            actor.GetCreatureNode()?.Body is Node2D body && body.HasMethod("begin_skill") &&
            MakeStage(actor.GetVfxContainer(), "begin") is { } stage
                ? new PippiSkillDisplay(play, style, body, stage) : null;
    }

    private static Node2D? MakeStage(Node? parent, string entry)
    {
        if (TestMode.IsOn || parent is null || !ResourceLoader.Exists(ScenePath) || GD.Load<PackedScene>(ScenePath) is not { } packed)
            return null;
        var stage = packed.Instantiate<Node2D>();
        if (!stage.HasMethod(entry))
        {
            stage.Free();
            return null;
        }
        parent.AddChildSafely(stage);
        return stage;
    }

    private void Pulse(SkillCue cue, Vector2? at = null, int variant = 0)
    {
        if (_finished || !GodotObject.IsInstanceValid(_stage))
            return;
        if (GodotObject.IsInstanceValid(_body))
            _body.Call("beat_skill", _motion, (int)cue);
        _stage.Call("pulse", (int)cue, at ?? Vector2.Zero, at.HasValue, variant);
    }

    internal static void Confirm(CardModel card, int count = 1)
    {
        if (count > 0 && Current.Value is { } display && display._play.Card == card)
            display.Pulse(SkillCue.Select, variant: count);
    }

    internal static void Accent(SkillStyle style, SkillCue cue, Creature actor, Creature? target = null)
    {
        var room = NCombatRoom.Instance;
        var anchor = (target ?? actor).GetCreatureNode() ?? room?.GetCreatureNodeIncludingDying(target ?? actor);
        if (anchor is null || MakeStage(actor.GetVfxContainer() ?? room?.CombatVfxContainer, "accent") is not { } stage)
            return;
        stage.Call("accent", (int)style, (int)cue, anchor.VfxSpawnPosition);
        if (cue == SkillCue.Rescue && actor.GetCreatureNode()?.Body is Node2D body && body.HasMethod("recover_skill"))
            body.Call("recover_skill");
    }

    internal static void UiAccent(Node parent, Vector2 anchor, SkillStyle style)
    {
        if (MakeStage(parent, "accent") is not { } stage)
            return;
        stage.Scale = Vector2.One * 0.58f;
        stage.Call("accent", (int)style, (int)SkillCue.Pay, anchor);
    }

    internal static Task PrimeAuto(CardPlay play) =>
        Current.Value is { Style: SkillStyle.Auto } display && display._play == play
            ? Cmd.CustomScaledWait(0.22f, 0.41f)
            : Task.CompletedTask;

    internal static IDisposable? TrackQueue(CardPlay root, CardModel child)
    {
        if (Current.Value is not { } live || live._play != root ||
            live.Style is not (SkillStyle.Auto or SkillStyle.Relax or SkillStyle.Furioso))
            return null;
        return new QueuedPlay(live, child);
    }

    internal static void BeforeChild(CardPlay play)
    {
        if (Queue.Value is not { } queue || queue.Card != play.Card ||
            (queue.Display.Style != SkillStyle.Furioso && !play.IsFirstInSeries))
            return;
        var node = play.Target?.GetCreatureNode();
        queue.Display.Pulse(SkillCue.Queue, node?.VfxSpawnPosition, play.PlayIndex);
    }

    private sealed class QueuedPlay : IDisposable
    {
        private readonly QueuedPlay? _previous;
        internal QueuedPlay(PippiSkillDisplay display, CardModel card)
        {
            Display = display;
            Card = card;
            _previous = Queue.Value;
            Queue.Value = this;
        }
        internal PippiSkillDisplay Display { get; }
        internal CardModel Card { get; }
        public void Dispose() { if (Queue.Value == this) Queue.Value = _previous; }
    }

    private void Detach()
    {
        if (Current.Value == this)
            Current.Value = _parent;
    }

    private void Finish()
    {
        if (_finished)
            return;
        if (Style is (SkillStyle.Disco or SkillStyle.Hit300) && Owner.CurrentHp > _hp)
            Pulse(SkillCue.Heal);
        _finished = true;
        Detach();
        if (GodotObject.IsInstanceValid(_body))
        {
            _body.Call("finish_skill", _motion);
            if (Style == SkillStyle.Auto)
                _body.Call("finish_auto");
        }
        if (GodotObject.IsInstanceValid(_stage))
            _stage.Call("finish");
    }

    [HarmonyPatch]
    private static class PlayMotion
    {
        private static IEnumerable<MethodBase> TargetMethods()
        {
            yield return AccessTools.DeclaredMethod(typeof(BeatmapCard), "OnPlay");
            foreach (var type in Styles.Keys.Where(type => !typeof(BeatmapCard).IsAssignableFrom(type)))
                yield return AccessTools.DeclaredMethod(type, "OnPlay");
        }

        private static void Prefix(CardPlay __1, out PippiSkillDisplay? __state) => __state = Begin(__1);

        private static void Postfix(PippiSkillDisplay? __state, ref Task __result)
        {
            if (__state is null)
                return;
            __state.Detach();
            __result = Complete(__result, __state);
        }

        private static async Task Complete(Task task, PippiSkillDisplay display)
        {
            try { await task; }
            finally { display.Finish(); }
        }

        private static void Finalizer(Exception? __exception, PippiSkillDisplay? __state)
        {
            if (__exception is not null)
                __state?.Finish();
        }
    }

    [HarmonyPatch(typeof(Hook), nameof(Hook.AfterBlockGained))]
    private static class BlockPulse
    {
        private static void Prefix(Creature creature, decimal amount, CardModel? cardSource)
        {
            if (amount > 0 && Current.Value is { } live && live._play.Card == cardSource && creature == live.Owner)
                live.Pulse(SkillCue.Guard);
        }
    }

    [HarmonyPatch(typeof(Hook), nameof(Hook.AfterCardDrawn))]
    private static class DrawPulse
    {
        private static void Prefix(CardModel card)
        {
            if (Current.Value is { } live && card.Owner == live._play.Player &&
                live.Style is SkillStyle.Warmup or SkillStyle.Miss or SkillStyle.Flow or SkillStyle.BonusPp or
                    SkillStyle.DeleteBeatmap or SkillStyle.Bookmark or SkillStyle.SaveMe or SkillStyle.Hit300 or
                    SkillStyle.CampOvertime or SkillStyle.DoubleTime or SkillStyle.Furioso or SkillStyle.NoFail or SkillStyle.ScoreV2)
                live.Pulse(SkillCue.Draw);
        }
    }

    [HarmonyPatch(typeof(Hook), nameof(Hook.AfterCardChangedPiles))]
    private static class ChoicePulse
    {
        private static void Prefix(CardModel card, PileType oldPile)
        {
            if (Current.Value is { } live && card.Owner == live._play.Player && card != live._play.Card &&
                card.Pile?.Type == PileType.Hand && oldPile != PileType.Hand &&
                live.Style is SkillStyle.Replay or SkillStyle.EzPower or SkillStyle.SongSelect or SkillStyle.SkipIntro or SkillStyle.Community)
                live.Pulse(SkillCue.Select, variant: (int)oldPile);
        }
    }

    [HarmonyPatch(typeof(Hook), nameof(Hook.AfterCardExhausted))]
    private static class ExhaustPulse
    {
        private static void Prefix(CardModel card, bool causedByEthereal)
        {
            if (!causedByEthereal && Current.Value is { } live && card.Owner == live._play.Player && card != live._play.Card &&
                live.Style is SkillStyle.Miss or SkillStyle.BoxSelect or SkillStyle.DeleteBeatmap)
                live.Pulse(SkillCue.Exhaust);
        }
    }

    [HarmonyPatch(typeof(Hook), nameof(Hook.AfterPowerAmountChanged))]
    private static class PowerPulse
    {
        private static void Prefix(PowerModel power, decimal amount, CardModel? cardSource)
        {
            if (amount <= 0 || Current.Value is not { } live || live._play.Card != cardSource)
                return;
            var anchor = power.Owner.GetCreatureNode()?.VfxSpawnPosition;
            if (power is BpmPower)
                live.Pulse(SkillCue.Tempo);
            else if (power is WeakPower or ArtifactPower or RitualPower or BookmarkPower or CycleHitPower or BufferPower or
                BarricadePower or CinemaLightPower or NoFailModPower or DoubletapPower)
                live.Pulse(SkillCue.Effect, anchor);
            if ((live.Style == SkillStyle.Cinema && power is (BarricadePower or CinemaLightPower)) ||
                (live.Style == SkillStyle.Tsukinami && power is RitualPower))
                MarkedPowers.GetOrCreateValue(power);
        }
    }

    [HarmonyPatch(typeof(Hook), nameof(Hook.ShouldClearBlock))]
    private static class CurtainRetained
    {
        [HarmonyPriority(Priority.Last)]
        private static void Postfix(Creature __1, AbstractModel __2, bool __result)
        {
            if (!__result && __1.Block > 0 && __2 is PowerModel power && MarkedPowers.TryGetValue(power, out _))
                Accent(SkillStyle.Cinema, SkillCue.Effect, __1);
        }
    }

    [HarmonyPatch(typeof(RitualPower), nameof(RitualPower.AfterSideTurnEnd))]
    private static class RitualTick
    {
        private static void Prefix(RitualPower __instance, IEnumerable<Creature> participants, out int? __state)
        {
            __state = MarkedPowers.TryGetValue(__instance, out _) && participants.Contains(__instance.Owner)
                ? __instance.Owner.GetPowerAmount<StrengthPower>() : null;
        }

        private static void Postfix(RitualPower __instance, int? __state, ref Task __result)
        {
            if (__state is int before)
                __result = ShowRitual(__result, __instance.Owner, before);
        }

        private static async Task ShowRitual(Task apply, Creature creature, int before)
        {
            await apply;
            if (creature.GetPowerAmount<StrengthPower>() > before)
                Accent(SkillStyle.Tsukinami, SkillCue.Effect, creature);
        }
    }
}
