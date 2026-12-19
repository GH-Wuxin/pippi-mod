using System.Reflection;
using BaseLib.Extensions;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Helpers;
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

    private sealed class Cast(string key, string effect, Vector2 start, int flags)
    {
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

    private static Node2D? Stage()
    {
        if (TestMode.IsOn || NCombatRoom.Instance?.CombatVfxContainer is not { } layer ||
            !GodotObject.IsInstanceValid(layer) || !layer.IsInsideTree() || layer.IsQueuedForDeletion()) return null;
        if (layer.GetNodeOrNull<Node2D>(NodeName) is { } active)
            return active.IsQueuedForDeletion() ? null : active;
        if (!ResourceLoader.Exists(Path) || GD.Load<PackedScene>(Path) is not { } packed) return null;
        var stage = packed.Instantiate<Node2D>();
        if (!stage.HasMethod("inscribe"))
        {
            stage.Free();
            return null;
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

    private static void Begin(CardPlay play)
    {
        if (Stage() is not { } stage || play.Card is not PippiCard card) return;
        var actor = play.Player.Creature;
        if (!actor.IsAlive || actor.GetCreatureNode() is not { } node) return;
        // These guards already draw on the equipped pen. Keep the separate counterattack echo.
        if (card is DefendPippi or PenDefense && PippiSkillDisplay.Supports(play)) return;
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
            if (card is BeatmapCard && ChartRules.For(play.Player).IsChanging(card)) flags |= 1 << 18;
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
            Current.Value = new Cast(key, effect, from, flags);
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

    // Patch each concrete implementation exactly once. BeatmapCard owns one sealed OnPlay for all maps.
    [HarmonyPatch]
    private static class Enter
    {
        private static IEnumerable<MethodBase> TargetMethods() =>
            typeof(PippiCard).Assembly.GetTypes()
                .Where(type => typeof(PippiCard).IsAssignableFrom(type))
                .Select(type => type.GetMethod("OnPlay", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
                .OfType<MethodInfo>().Where(method => !method.IsAbstract);

        private static void Prefix(CardPlay __1, out Cast? __state)
        {
            __state = Current.Value;
            Current.Value = null;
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
