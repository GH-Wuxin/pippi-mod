using System.Reflection;
using BaseLib.Extensions;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Cards;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.TestSupport;
using Pippi.PippiCode.Cards;
using Pippi.PippiCode.Powers;

namespace Pippi.PippiCode.Character;

/// <summary>Local-only drawing. No waits, RNG calls, new actions, or changes to gameplay tasks.</summary>
internal static class PippiCardFolio
{
    private const string Path = MainFile.ResPath + "/scenes/vfx/folio/folio.tscn";
    private const string NodeName = "PippiFolio";
    private static readonly AsyncLocal<Cast?> Current = new();
    private static bool _warned;

    private sealed class Cast(string key, string effect, Vector2 start, int flags, ulong actor, bool redirect)
    {
        internal readonly ulong Actor = actor;
        internal readonly bool Redirect = redirect;
        internal readonly string Key = key;
        internal readonly string Effect = effect;
        internal readonly int Flags = flags;
        internal Vector2 Start = start;
        internal int Index;
    }

    private static void Warn(Exception ex)
    {
        // A missing optional resource must never abort a card, even while quitting a run.
        if (_warned) return;
        _warned = true;
        GD.PushWarning($"Pippi folio unavailable: {ex.Message}");
    }

    private static Node2D? Stage(Node2D? backdrop = null)
    {
        Node? layer = (Node?)backdrop ?? NCombatRoom.Instance?.CombatVfxContainer;
        if (TestMode.IsOn || layer == null || !GodotObject.IsInstanceValid(layer) || !layer.IsInsideTree() || layer.IsQueuedForDeletion()) return null;
        if (layer.GetNodeOrNull<Node2D>(NodeName) is { } active)
            return active.IsQueuedForDeletion() ? null : active;
        if (!ResourceLoader.Exists(Path) || GD.Load<PackedScene>(Path) is not { } packed) return null;
        var stage = packed.Instantiate<Node2D>();
        if (!stage.HasMethod("inscribe"))
        {
            stage.Free();
            return null;
        }
        // Keep the room's shared hits in front of enemies. A self-cast
        // travels with its own performer, behind the hands and the face.
        if (backdrop != null)
        {
            stage.ZIndex = 0;
            stage.ShowBehindParent = true;
        }
        layer.AddChildSafely(stage);
        return stage;
    }

    // Retain the original fallback for installations which have the DLL but an older resource pack.
    internal static bool OwnsCast(CardPlay play)
    {
        if (play.Card is not (PenLift or GripTape or CountIn or TempoBrake or HitWindow or GuideRing or
            NewCombo or SightRead or PracticeLoop or OffsetShift or ScorePush or MapEditor or HitSound or MuscleMemory))
            return false;
        try { return Stage() != null; }
        catch (Exception ex) { Warn(ex); return false; }
    }

    private static void Draw(Node2D stage, string key, Vector2 from, Vector2 to, int index, int flags)
    {
        FastPresentation.Pace(stage);
        stage.Call("inscribe", key, from, to, index, flags);
    }

    internal static bool Echo(Creature who, string key, Creature? source = null, int value = 0)
    {
        try
        {
            if (Stage() is not { } stage || who.GetCreatureNode() is not { } actor) return false;
            var at = actor.VfxSpawnPosition;
            Draw(stage, key, source?.GetCreatureNode()?.VfxSpawnPosition ?? at, at, value, (1 << 10) | (LightMode.For(who.Player ?? source?.Player) ? 4 : 0));
            return true;
        }
        catch (Exception ex) { Warn(ex); return false; }
    }

    // Only the owning performer draws these objects. Enemy impacts and
    // ongoing power feedback still use their regular world-space paths.
    internal static bool HasCardProps(Node? rig, CardModel card) =>
        rig is not null && rig.HasMethod("has_card_props") &&
        (card is KiaiTime { Light: true } ||
         rig.Call("has_card_props", card.Id.Entry.RemovePrefix().ToLowerInvariant()).AsBool());

    private static bool FollowsReceiver(PippiCard card) =>
        card.TargetType != TargetType.AllEnemies || card is SideToSide;

    // Bind the pose once before shared, dedicated and stage-free effects split.
    private static void BeginPose(CardPlay play)
    {
        if (TestMode.IsOn || play.Card is not PippiCard card || play.Player.Character is not Pippi ||
            play.Player.Creature is not { IsAlive: true } actor ||
            actor.GetCreatureNode()?.Body is not Node2D body || !body.HasMethod("begin_card_motion"))
            return;

        var key = card.Id.Entry.RemovePrefix().ToLowerInvariant();
        void VisualContext()
        {
            if (card is Stack && body.HasMethod("set_stack_layers"))
            {
                int layers = card.Light ? ChartRules.For(play.Player).StackBlocks() : card.DynamicVars["Times"].IntValue;
                body.Call("set_stack_layers", layers);
                return;
            }
            if (card is KyouranHeyKids && body.HasMethod("set_visual_change"))
            {
                body.Call("set_visual_change", ChartRules.For(play.Player).IsChanging(card));
                return;
            }
            if (card is not (SalvageCombo or ComboBreak or EverythingWillFreeze or TearRain or NewCombo or ScoreV2Mod or ScorePush or GenryuuKaiko or Collab or TagCoOp or Ready or Mutual or Spectate or Multiplayer))
                return;
            if (!body.HasMethod("set_card_visual_context")) return;
            int hand = play.Player.PlayerCombatState?.Hand.Cards.Count(c => c != card) ?? 0;
            int recoverable = card is GenryuuKaiko { Light: false }
                ? Math.Min(PileType.Discard.GetPile(play.Player).Cards.Count, Math.Max(0, CardPile.MaxCardsInHand - hand))
                : 0;
            body.Call("set_card_visual_context", key, PippiFight.For(actor)?.Combo ?? 0,
                play.Player.RunState.Players.Count, hand, recoverable);
        }

        var receiver = play.Target != actor ? play.Target?.GetCreatureNode() : null;
        if (receiver != null)
        {
            body.Call("begin_card_motion", key, card.Light, card.IsUpgraded, receiver.VfxSpawnPosition, true, receiver);
            VisualContext();
            return;
        }

        // Never roll for a cosmetic target. A random attack starts facing
        // the formation and follows the actual receiver once resolved.
        body.Call("begin_card_motion", key, card.Light, card.IsUpgraded,
            FormationCenter(actor), FollowsReceiver(card));
        VisualContext();
    }

    private static Vector2 FormationCenter(Creature actor)
    {
        Vector2 center = Vector2.Zero;
        int seen = 0;
        foreach (var enemy in actor.CombatState?.HittableEnemies ?? [])
        {
            if (enemy.GetCreatureNode() is not { } node) continue;
            center += node.VfxSpawnPosition;
            seen++;
        }
        return seen > 0 ? center / seen : Vector2.Inf;
    }

    // Some commands open their next signature after target selection or
    // another card's auto-play. The outer async scope still owns its score.
    internal static void ResumePose(Node2D body, Vector2 focus, CanvasItem? receiver)
    {
        if (Current.Value is not { } cast || cast.Actor != body.GetInstanceId() || !body.HasMethod("continue_card_motion")) return;
        try
        {
            body.Call("continue_card_motion", cast.Key, (cast.Flags & 4) != 0, (cast.Flags & 1) != 0,
                focus, receiver is null ? default(Variant) : (Variant)receiver, cast.Redirect);
        }
        catch (Exception ex) { Warn(ex); }
    }

    private static void Begin(CardPlay play)
    {
        if (TestMode.IsOn || play.Card is not PippiCard card) return;
        var actor = play.Player.Creature;
        if (!actor.IsAlive || actor.GetCreatureNode() is not { } node) return;
        // Auto owns the drawing surface for the entire queue. Keep enemy impacts.
        if (card is AutoMod or Tsukinami { Light: true } || (card.Type != CardType.Attack &&
                (PippiSkillDisplay.AutoActive(node.Body) || HasCardProps(node.Body, card)))) return;
        // These guards already draw on the equipped pen. Keep the separate counterattack echo.
        if (card is DefendPippi or PenDefense && PippiSkillDisplay.Supports(play)) return;
        var backdrop = card.Type != CardType.Attack && card.TargetType != TargetType.AllEnemies &&
            (play.Target == null || play.Target == actor) && node.Body is Node2D body &&
            body.HasMethod("begin_card_motion") ? body : null;
        if (Stage(backdrop) is not { } stage) return;
        var from = node.VfxSpawnPosition;
        var key = card.Id.Entry.RemovePrefix().ToLowerInvariant();
        int combo = PippiFight.For(actor)?.Combo ?? 0;
        if (card is ScorePush && combo < 50) return;
        int flags = (card.IsUpgraded ? 1 : 0) | (combo < 100 ? 2 : 0) |
            (LightMode.For(play.Player) ? 4 : 0) | (PippiBalance.IsManual(play) ? 0 : 8);
        if (card.Light && play.Player.PlayerCombatState != null)
        {
            var info = ChartRules.For(play.Player).Info(play);
            if (info.Sequence) flags |= 2048;
            if (Ancients.RankedGifts.Chart(card) && ChartRules.For(play.Player).IsChanging(card)) flags |= 1 << 18;
            if (card is Reupload) flags |= Math.Min(63, PileType.Exhaust.GetPile(play.Player).Cards.Count + 1) << 12;
            if (card is SnapStop) flags |= Math.Min(63, actor.Block) << 12;
        }
        int bpm = actor.GetPowerAmount<BpmPower>();
        if (card is OffsetShift && (!card.Light || ChartRules.CanPay(play.Player, 30)))
            flags |= 16;
        if (card is SliderTail)
            flags |= PileType.Hand.GetPile(play.Player).Cards.Where(c => c != card && c.ShouldRetainThisTurn)
                .Take(2).Count() << 5;
        if (card is WaitForApproach wait)
            flags |= Math.Clamp(wait.HeldDamage / Math.Max(1, wait.DynamicVars["Charge"].IntValue), 0, 3) << 7;
        if (bpm >= 200) flags |= 512;

        if (card.Type == CardType.Attack)
        {
            string effect = card switch
            {
                StreamAttack => "vfx/pippi_stream_hit",
                TheBigBlack => "vfx/pippi_black_hit",
                YomiYori => "vfx/vfx_big_slash_impact",
                FlashlightMod => "vfx/pippi_flash_hit",
                WaitForApproach => "vfx/pippi_approach_hit",
                _ => PippiCardAttacks.EnemyHitEffect
            };
            Current.Value = new Cast(key, effect, from, flags, node.Body?.GetInstanceId() ?? 0,
                FollowsReceiver(card));
            return;
        }

        if (card is OffsetShift)
        {
            foreach (var enemy in actor.CombatState?.HittableEnemies ?? [])
                if (enemy.GetCreatureNode() is { } receiver)
                    Draw(stage, key, from, receiver.VfxSpawnPosition, 0, flags);
            return;
        }
        var at = play.Target?.GetCreatureNode()?.VfxSpawnPosition ?? from;
        Draw(stage, key, from, at, play.PlayIndex, flags);
    }

    // Start after song-change triggers and their nested plays. The fire track
    // has no native attack command and only one stage for the whole deck.
    internal static Node2D? BeginFire(CardPlay play)
    {
        try
        {
            if (TestMode.IsOn || play.Player.Creature.GetCreatureNode() is not { } node ||
                PippiSkillDisplay.AutoActive(node.Body)) return null;
            BeginPose(play);
            if (Stage() is not { } stage || !stage.HasMethod("begin_fire")) return null;
            FastPresentation.Pace(stage);
            var center = FormationCenter(play.Player.Creature);
            if (!center.IsFinite()) return null;
            return stage.Call("begin_fire", node.VfxSpawnPosition, center, node.Body,
                BeatmapSfxBus.GetOrCreate()).AsGodotObject() as Node2D;
        }
        catch (Exception ex) { Warn(ex); return null; }
    }

    // The native queue reparents the card on the first frame after OnPlay.
    internal static void BindFireCard(Node2D stage, CardModel card)
    {
        try
        {
            if (NCard.FindOnTable(card, PileType.Play) is { } face)
                stage.Call("bind_card", face);
        }
        catch (Exception ex) { Warn(ex); }
    }

    // Patch each concrete implementation exactly once. BeatmapCard owns one sealed OnPlay for all maps.
    [HarmonyPatch]
    private static class Enter
    {
        private static IEnumerable<MethodBase> TargetMethods() =>
            typeof(PippiCard).Assembly.GetTypes()
                .Where(type => typeof(PippiCard).IsAssignableFrom(type))
                .Select(type => type.GetMethod("OnPlay", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
                .OfType<MethodInfo>().Where(method => !method.IsAbstract);

        [HarmonyPriority(Priority.First)]
        private static void Prefix(CardPlay __1, out Cast? __state)
        {
            __state = Current.Value;
            Current.Value = null;
            if (__1.Card is ThroughTheFireAndFlames { Light: true }) return;
            try { BeginPose(__1); }
            catch (Exception ex) { Warn(ex); }
            try { Begin(__1); }
            catch (Exception ex) { Warn(ex); }
        }
        // Async methods captured their own context before yielding. Do not wrap their returned Task.
        private static void Finalizer(Cast? __state) => Current.Value = __state;
    }

    [HarmonyPatch(typeof(PartyVisuals), nameof(PartyVisuals.Hit))]
    private static class Seat
    {
        private static void Prefix(Creature from)
        {
            if (Current.Value is { Key: "multiplayer" } cast && from.GetCreatureNode() is { } node)
                cast.Start = node.VfxSpawnPosition;
        }
    }

    // Run before SignatureAttack optionally consumes the native hit VFX. The command has already
    // resolved random, redirected and AoE targets here. A no-hit card emits no phantom damage.
    [HarmonyPatch(typeof(VfxCmd), nameof(VfxCmd.PlayVfx))]
    private static class Contact
    {
        [HarmonyPriority(Priority.First)]
        private static void Prefix(Vector2 __0, string __1)
        {
            if (Current.Value is not { } cast || cast.Effect != __1) return;
            try
            {
                if (Stage() is { } stage)
                    Draw(stage, cast.Key, cast.Start, __0, cast.Index++, cast.Flags);
            }
            catch (Exception ex) { Warn(ex); }
        }
    }
}
