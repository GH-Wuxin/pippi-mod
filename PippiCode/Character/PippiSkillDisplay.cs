using System.Reflection;
using System.Runtime.CompilerServices;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Nodes.Cards;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Nodes.Vfx;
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

internal enum SkillCue { Guard = 1, Tempo, Draw, Select, Exhaust, Queue, Effect, Heal, Pay, Rescue, Energy }

internal sealed class PippiSkillDisplay
{
    private const string ScenePath = MainFile.ResPath + "/scenes/vfx/pippi_skill_stage.tscn";
    private const string SelectionExhaustPath = MainFile.ResPath + "/scenes/vfx/pippi_exhaust_selection.tscn";
    private const string CardArrivalPath = MainFile.ResPath + "/scenes/vfx/pippi_card_arrival.tscn";
    private static readonly AsyncLocal<PippiSkillDisplay?> Current = new();
    private static readonly AsyncLocal<QueuedPlay?> Queue = new();
    private static readonly AsyncLocal<RitualPower?> ActiveRitual = new();
    private static readonly ConditionalWeakTable<PowerModel, WornSkill> MarkedPowers = new();
    private static readonly ConditionalWeakTable<CardModel, SelectedExhaustMark> SelectedCards = new();
    private static readonly ConditionalWeakTable<CardModel, HashSet<int>> DoubletapRepeats = new();
    private static readonly Dictionary<Type, SkillStyle> Styles = new()
    {
        [typeof(PenLift)] = SkillStyle.Defend,
        [typeof(GripTape)] = SkillStyle.PenDefense,
        [typeof(CountIn)] = SkillStyle.Flow,
        [typeof(TempoBrake)] = SkillStyle.BreakSection,
        [typeof(HitWindow)] = SkillStyle.Collection,
        [typeof(GuideRing)] = SkillStyle.LowAr,
        [typeof(NewCombo)] = SkillStyle.Warmup,
        [typeof(SightRead)] = SkillStyle.Bookmark,
        [typeof(PracticeLoop)] = SkillStyle.Flow,
        [typeof(OffsetShift)] = SkillStyle.LowAr,
        [typeof(ScorePush)] = SkillStyle.DoubleTime,
        [typeof(MapEditor)] = SkillStyle.Collection,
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

    private sealed record WornSkill(SkillStyle Style);

    private readonly PippiSkillDisplay? _parent;
    private readonly CardPlay _play;
    private readonly Node2D _body;
    private readonly Node2D? _stage;
    private readonly int _motion;
    private readonly int _hp;
    private bool _finished;

    private PippiSkillDisplay(CardPlay play, SkillStyle style, Node2D body, Node2D? stage)
    {
        _play = play;
        Style = style;
        _body = body;
        _stage = stage;
        _hp = play.Player.Creature.CurrentHp;
        _parent = Current.Value;
        _motion = body.Call("begin_skill", (int)style).AsInt32();
        if (stage != null)
        {
            var creature = play.Player.Creature.GetCreatureNode()!;
            if (Owner.GetBackVfxContainer() is { } backLayer)
                stage.Call("set_back_layer", backLayer);
            FastPresentation.Pace(stage);
            stage.Call("begin", (int)style, body, creature.VfxSpawnPosition, Owner.GetPowerAmount<BpmPower>());
        }
        Current.Value = this;
    }

    private SkillStyle Style { get; }
    private Creature Owner => _play.Player.Creature;

    internal static bool Supports(CardPlay play) => !PippiCardFolio.OwnsCast(play) && Styles.ContainsKey(play.Card.GetType()) && ResourceLoader.Exists(ScenePath) &&
        play.Player.Creature.GetCreatureNode()?.Body is Node2D body && body.HasMethod("begin_skill");

    internal static bool AutoActive(Node? body) => body is not null && body.HasMethod("is_auto_active") &&
        body.Call("is_auto_active").AsBool();

    internal static bool Holding(Node2D? body) => body is not null && body.HasMethod("is_skill_active") &&
        body.Call("is_skill_active").AsBool();

    internal static bool HasBlockMotion(Creature creature, CardPlay? cardPlay) =>
        Current.Value is { _finished: false } live && live.Owner == creature && live._play == cardPlay &&
        live.Style is SkillStyle.Defend or SkillStyle.HandSpeed or SkillStyle.Flow or SkillStyle.SpeedChange or
            SkillStyle.Doubletap or SkillStyle.LowAr or SkillStyle.Collection or SkillStyle.SaveMe or
            SkillStyle.MyLove or SkillStyle.Sidetracked or SkillStyle.Cinema or SkillStyle.Stack or
            SkillStyle.PenDefense or SkillStyle.Hit300 or SkillStyle.Salvage or SkillStyle.BonusPp or SkillStyle.Bookmark or
            SkillStyle.BoxSelect or SkillStyle.BreakSection or SkillStyle.DeleteBeatmap;

    // Keep the native label, persistent icon, timings and block feedback. Only
    // move the transient buff illustration while Pippi is performing a card.
    [HarmonyPatch(typeof(NPowerAppliedVfx), nameof(NPowerAppliedVfx._Ready))]
    private static class GuardIcon
    {
        private static void Postfix(NPowerAppliedVfx __instance, PowerModel ____power)
        {
            if (____power.Owner.Player?.Character is not Pippi ||
                ____power.Owner.GetCreatureNode()?.Body is not Node2D rig ||
                __instance.GetNodeOrNull<TextureRect>("Icon") is not { } icon) return;
            if (____power is PenDefensePower or BpmPower && rig.HasMethod("is_guarding") &&
                rig.Call("is_guarding").AsBool())
            {
                icon.Hide();
                return;
            }
            if (____power is not (PippiPower or IntangiblePower) || ____power.TypeForCurrentAmount != PowerType.Buff ||
                !rig.HasMethod("is_card_motion_active") || !rig.Call("is_card_motion_active").AsBool()) return;

            // Anchor above the rear shoulder even when the player faces left.
            // The game tweens scale and opacity, so keep both properties intact.
            var local = __instance.GetGlobalTransformWithCanvas().AffineInverse() * rig.GetGlobalTransformWithCanvas();
            var center = local * new Vector2(-111, -302);
            var side = 94f * local.X.Length();
            if (side < 1 || !center.IsFinite()) return;
            Resize(icon, center, side);
            if (icon.GetNodeOrNull<TextureRect>("IconEcho") is { } echo)
                Resize(echo, icon.Size * .5f, side);
        }

        private static void Resize(TextureRect icon, Vector2 center, float side)
        {
            icon.ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize;
            icon.StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered;
            icon.Size = Vector2.One * side;
            icon.PivotOffset = icon.Size * .5f;
            icon.Position = center - icon.PivotOffset;
        }
    }

    private static PippiSkillDisplay? Begin(CardPlay play)
    {
        var actor = play.Player.Creature;
        if (TestMode.IsOn || actor.Player?.Character is not Pippi || actor.IsDead || PippiCardFolio.OwnsCast(play) ||
            !Styles.TryGetValue(play.Card.GetType(), out var style) ||
            actor.GetCreatureNode()?.Body is not Node2D body || !body.HasMethod("begin_skill"))
            return null;
        // Auto draws its tablet in the performer's coordinate space. A queued skill
        // can still update its powers and wear indicators without opening a second stage.
        if (style == SkillStyle.Auto || play.Card is Tsukinami { Light: true } ||
            AutoActive(body) || PippiCardFolio.HasCardProps(body, play.Card))
            return new PippiSkillDisplay(play, style, body, null);
        return MakeStage(actor.GetVfxContainer(), "begin") is { } stage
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
        if (_finished || _motion == 0)
            return;
        if (GodotObject.IsInstanceValid(_body))
            _body.Call("beat_skill", _motion, (int)cue);
        if (_stage is not null && GodotObject.IsInstanceValid(_stage))
            _stage.Call("pulse", (int)cue, at ?? Vector2.Zero, at.HasValue, variant);
    }

    internal static void Confirm(CardModel card, int count = 1)
    {
        if (count > 0 && Current.Value is { } display && display._play.Card == card)
            display.Pulse(SkillCue.Select, variant: count);
    }

    internal static void MarkEncore(CardModel source, CardModel chosen)
    {
        if (Current.Value is { Style: SkillStyle.Furioso } live && live._play.Card == source)
            ShowCardArrival(chosen, live.Style);
    }

    internal static void ConfirmPayout(CardModel source)
    {
        if (Current.Value is { Style: SkillStyle.BonusPp } live && live._play.Card == source)
            live.Pulse(SkillCue.Pay);
    }

    internal static void ConfirmEnergy(CardModel source)
    {
        if (Current.Value is { } live && live._play.Card == source)
            live.Pulse(SkillCue.Energy);
    }

    internal static void MarkGift(CardModel source, CardModel granted)
    {
        if (Current.Value is { Style: SkillStyle.Community } live && live._play.Card == source)
        {
            live.Pulse(SkillCue.Select);
            ShowCardArrival(granted, live.Style);
        }
    }

    internal static void SaveCampCoupon(CardModel card)
    {
        if (Current.Value is { Style: SkillStyle.CampOvertime } live && live._play.Card == card)
            live.Pulse(SkillCue.Pay);
    }

    internal static void MarkRetained(CardModel source, CardModel retained)
    {
        if (Current.Value is { Style: SkillStyle.Collection } live && live._play.Card == source)
            ShowCardArrival(retained, live.Style);
    }

    internal static IDisposable? TrackExhaust(CardModel card, SkillStyle style) =>
        TestMode.IsOn ? null : new SelectedExhaustMark(card, style);

    private sealed class SelectedExhaustMark : IDisposable
    {
        private readonly CardModel _card;
        internal SkillStyle Style { get; }

        internal SelectedExhaustMark(CardModel card, SkillStyle style)
        {
            _card = card;
            Style = style;
            SelectedCards.AddOrUpdate(card, this);
        }

        public void Dispose()
        {
            if (SelectedCards.TryGetValue(_card, out var active) && ReferenceEquals(active, this))
                SelectedCards.Remove(_card);
        }
    }

    internal static void AnimateSelectedExhaust(NCard view, Control nativeEffect)
    {
        if (view.Model is not { } model || !SelectedCards.TryGetValue(model, out var selection) ||
            !ResourceLoader.Exists(SelectionExhaustPath) || GD.Load<PackedScene>(SelectionExhaustPath) is not { } packed)
            return;
        var stamp = packed.Instantiate<Node2D>();
        stamp.Name = selection.Style switch
        {
            SkillStyle.DeleteBeatmap => "PippiDeleteStamp",
            SkillStyle.BoxSelect => "PippiBoxSelection",
            SkillStyle.Miss => "PippiMissMark",
            _ => stamp.Name
        };
        stamp.Call("bind", view, (int)selection.Style);
        nativeEffect.AddChildSafely(stamp);
    }

    internal static void Accent(SkillStyle style, SkillCue cue, Creature actor, Creature? target = null)
    {
        if (style == SkillStyle.NoFail && cue == SkillCue.Rescue && Figure(actor, "catch_no_fail") is { } rig)
        {
            // The net catches the hit and starts the recovery pose itself.
            rig.Call("catch_no_fail");
            return;
        }
        if (style == SkillStyle.Collection && cue == SkillCue.Tempo && Figure(actor, "open_collection_folder") is { } performer)
            performer.Call("open_collection_folder");
        var room = NCombatRoom.Instance;
        var anchor = (target ?? actor).GetCreatureNode() ?? room?.GetCreatureNodeIncludingDying(target ?? actor);
        if (anchor is null || MakeStage(actor.GetVfxContainer() ?? room?.CombatVfxContainer, "accent") is not { } stage)
            return;
        stage.Call("accent", (int)style, (int)cue, anchor.VfxSpawnPosition);
        if (cue == SkillCue.Rescue && actor.GetCreatureNode()?.Body is Node2D body && body.HasMethod("recover_skill"))
            body.Call("recover_skill");
    }

    internal static void CycleRedirect(Creature dealer, Creature redirected)
    {
        var room = NCombatRoom.Instance;
        if (dealer.GetCreatureNode() is not { } from || redirected.GetCreatureNode() is not { } to ||
            MakeStage(room?.CombatVfxContainer, "redirect") is not { } stage)
            return;
        stage.Call("redirect", from.VfxSpawnPosition, to.VfxSpawnPosition);
    }

    internal static void SetWear(Creature actor, SkillStyle style, int amount, bool reacted = false) =>
        Figure(actor, "set_skill_wear")?.Call("set_skill_wear", (int)style, amount, reacted);

    internal static void SetWrath(Creature actor, bool active)
    {
        if (Figure(actor, "set_wrath") is not { } rig) return;
        rig.Call("set_wrath", active);
        if (!active) return;

        var cue = GD.Load<AudioStream>(MainFile.ResPath + "/audio/vfx/wrath_enter.wav");
        if (cue == null) return;
        var sound = new AudioStreamPlayer { Name = "PippiWrathEntry", Stream = cue,
            Bus = BeatmapSfxBus.GetOrCreate(), VolumeDb = -3f };
        rig.AddChild(sound);
        sound.Finished += sound.QueueFree;
        sound.Play();
    }

    internal static void SetNoFailNet(Creature actor, bool enabled) =>
        Figure(actor, "set_no_fail_net")?.Call("set_no_fail_net", enabled);

    internal static void SetDoubletap(Creature actor, bool enabled) =>
        Figure(actor, "set_doubletap_ready")?.Call("set_doubletap_ready", enabled);

    internal static void UpdateCollectionFolder(Creature actor) =>
        Figure(actor, "set_collection_folder")?.Call("set_collection_folder",
            actor.Powers.OfType<CollectionPower>().Sum(power => power.Cards.Count));

    private static Node2D? Figure(Creature actor, string method) =>
        !TestMode.IsOn && actor.Player?.Character is Pippi &&
        actor.GetCreatureNode()?.Body is Node2D rig && rig.HasMethod(method) ? rig : null;

    internal static void QueueDoubletap(CardModel card, int replayIndex)
    {
        if (Figure(card.Owner.Creature, "reserve_doubletap") is { } figure)
        {
            DoubletapRepeats.GetOrCreateValue(card).Add(replayIndex);
            figure.Call("reserve_doubletap");
        }
    }

    private static void ShowCardArrival(CardModel card, SkillStyle style, bool fromExhaust = false)
    {
        if (NPlayerHand.Instance?.GetCard(card) is not Control view || !view.IsInsideTree() ||
            !ResourceLoader.Exists(CardArrivalPath) || GD.Load<PackedScene>(CardArrivalPath) is not { } scene)
            return;
        var mark = scene.Instantiate<Node2D>();
        view.AddChildSafely(mark);
        mark.Call("bind", view, (int)style, fromExhaust);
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
            live.Style is not (SkillStyle.Relax or SkillStyle.Furioso))
            return null;
        return new QueuedPlay(live, child);
    }

    internal static void BeforeChild(CardPlay play)
    {
        if (DoubletapRepeats.TryGetValue(play.Card, out var repeats))
        {
            if (repeats.Remove(play.PlayIndex))
                Figure(play.Player.Creature, "release_doubletap")?.Call("release_doubletap");
            if (play.IsLastInSeries)
            {
                DoubletapRepeats.Remove(play.Card);
                Figure(play.Player.Creature, "finish_doubletap_series")?.Call("finish_doubletap_series");
            }
        }

        // Follow the actual player, including cards chained indirectly by another
        // auto-play or replay. Only the outer Auto owns the pose and its release.
        if (Figure(play.Player.Creature, "note_auto_card") is { } rig && rig.Call("note_auto_card").AsBool())
            return;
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
        if (_motion != 0 && GodotObject.IsInstanceValid(_body))
            _body.Call("finish_skill", _motion);
        if (_stage is not null && GodotObject.IsInstanceValid(_stage))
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
            if (Current.Value is not { } live || card.Owner != live._play.Player || card == live._play.Card ||
                card.Pile?.Type != PileType.Hand || oldPile == PileType.Hand)
                return;
            if (live.Style is SkillStyle.Replay or SkillStyle.EzPower or SkillStyle.SongSelect or SkillStyle.SkipIntro)
                live.Pulse(SkillCue.Select, variant: (int)oldPile);
            if (live.Style is SkillStyle.SongSelect or SkillStyle.Replay or SkillStyle.EzPower or SkillStyle.SkipIntro)
                ShowCardArrival(card, live.Style, oldPile == PileType.Exhaust);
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
            if (MarkedPowers.TryGetValue(power, out var worn))
                RefreshWear(power.Owner, worn.Style);
            if (amount > 0 && power is StrengthPower && ActiveRitual.Value is { } ritual &&
                ritual.Owner == power.Owner && MarkedPowers.TryGetValue(ritual, out _))
                SetWear(ritual.Owner, SkillStyle.Tsukinami, ritual.Amount, reacted: true);
            if (amount <= 0 || Current.Value is not { } live || live._play.Card != cardSource)
                return;
            var anchor = power.Owner.GetCreatureNode()?.VfxSpawnPosition;
            if (power is BpmPower && power.Owner == live.Owner)
                live.Pulse(SkillCue.Tempo, variant: power.Amount);
            else if (power is WeakPower or ArtifactPower or RitualPower or BookmarkPower or CycleHitPower or UnforgivingShellPower or
                BarricadePower or CinemaLightPower or NoFailModPower or DoubletapPower)
                live.Pulse(SkillCue.Effect, anchor);
            if ((live.Style == SkillStyle.Unforgiving && power is UnforgivingShellPower) ||
                (live.Style == SkillStyle.Cinema && power is (BarricadePower or CinemaLightPower)) ||
                (live.Style == SkillStyle.Tsukinami && power is RitualPower) ||
                (live.Style == SkillStyle.PenDefense && power is PenDefensePower) ||
                (live.Style == SkillStyle.Salvage && power is SalvageComboPower))
            {
                MarkedPowers.AddOrUpdate(power, new WornSkill(live.Style));
                RefreshWear(power.Owner, live.Style);
            }
        }
    }

    private static void RefreshWear(Creature owner, SkillStyle style)
    {
        int count = owner.Powers.Where(active =>
            MarkedPowers.TryGetValue(active, out var mark) && mark.Style == style).Sum(active => active.Amount);
        if (count > 0 && style == SkillStyle.PenDefense && owner.GetPower<PenDefensePower>() is { } penDefense)
            count = penDefense.WearCount;
        SetWear(owner, style, count);
    }

    [HarmonyPatch(typeof(Creature), nameof(Creature.RemovePowerInternal))]
    private static class ClearWear
    {
        private static void Postfix(Creature __instance, PowerModel power)
        {
            if (MarkedPowers.TryGetValue(power, out var worn) && MarkedPowers.Remove(power))
                RefreshWear(__instance, worn.Style);
        }
    }

    [HarmonyPatch(typeof(Hook), nameof(Hook.ShouldClearBlock))]
    private static class CurtainRetained
    {
        [HarmonyPriority(Priority.Last)]
        private static void Postfix(Creature __1, AbstractModel __2, bool __result)
        {
            if (!__result && __1.Block > 0 && __2 is PowerModel power &&
                MarkedPowers.TryGetValue(power, out var worn) && worn.Style == SkillStyle.Cinema)
                SetWear(__1, worn.Style, power.Amount, reacted: true);
        }
    }

    [HarmonyPatch(typeof(RitualPower), nameof(RitualPower.AfterSideTurnEnd))]
    private static class RitualTick
    {
        private static void Prefix(RitualPower __instance, IEnumerable<Creature> participants,
            out RitualPower? __state)
        {
            __state = ActiveRitual.Value;
            if (MarkedPowers.TryGetValue(__instance, out _) && participants.Contains(__instance.Owner))
                ActiveRitual.Value = __instance;
        }

        private static void Finalizer(RitualPower? __state) => ActiveRitual.Value = __state;
    }
}
