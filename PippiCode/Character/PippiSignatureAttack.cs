using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Commands.Builders;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Vfx;
using MegaCrit.Sts2.Core.TestSupport;

namespace Pippi.PippiCode.Character;

internal enum SignatureAttack
{
    None, Yomi, BigBlack, Flashlight, Stream, Approach,
    Touch, Ooparts, HardRock, SideToSide, Overaim, PenPry,
    Jump, FullScreenJump, RepeatSlider, Rapid, HighAr, Opener, EndingSpike, FarmPp,
    ComboX2, FingerSwitch, Fingerlock, AimLock, MapBounty, DaidaiGenome, Strike, Combo, OveraimBounce
}

[HarmonyPatch]
internal sealed class PippiSignatureAttack : IDisposable
{
    internal const string CardStagePath = MainFile.ResPath + "/scenes/vfx/pippi_card_stage.tscn";
    private static readonly AsyncLocal<PippiSignatureAttack?> Current = new();

    private readonly PippiSignatureAttack? _previous;
    private readonly Node2D _rig;
    private readonly Node2D _stage;
    private readonly int _motion;
    private readonly string _hitEffect;
    private readonly List<Vector2> _localHits = [];
    private AttackCommand? _command;
    private readonly SignatureAttack _style;
    private readonly int _phase;
    private readonly bool _throwsStylus;
    private bool _queuedStylusImpact;
    private int _contacts;

    private PippiSignatureAttack(Node2D rig, Node2D stage, SignatureAttack style, string hitEffect,
        Godot.Collections.Array<Vector2> centers, Godot.Collections.Array<Vector2> feet,
        AttackCommand? command, int phase, Vector2? focus, CanvasItem? receiver)
    {
        _rig = rig;
        _stage = stage;
        _hitEffect = hitEffect;
        _throwsStylus = style is SignatureAttack.Overaim or SignatureAttack.OveraimBounce;
        _command = command;
        _style = style;
        if (style != SignatureAttack.OveraimBounce)
            PippiCardFolio.ResumePose(rig, centers.Count == 1 ? centers[0] : Vector2.Inf, receiver);
        _motion = style == SignatureAttack.OveraimBounce ? 0 : rig.Call("begin_signature", (int)style, phase).AsInt32();
        if (style == SignatureAttack.Overaim && centers.Count > 0 && rig.HasMethod("aim_signature"))
            rig.Call("aim_signature", _motion, centers[0]);
        _phase = style == SignatureAttack.Strike ? rig.Call("signature_variant").AsInt32() : phase;
        FastPresentation.Pace(stage);
        stage.Call("begin", (int)style, rig.GlobalPosition, centers, feet, _phase, rig,
            focus ?? Vector2.Zero, focus.HasValue);
        _previous = Current.Value;
        Current.Value = this;
    }

    internal static PippiSignatureAttack? Begin(Creature attacker, SignatureAttack style,
        string hitEffect, IEnumerable<Creature> targets, AttackCommand? command = null, int phase = 0,
        Creature? focus = null)
    {
        if (TestMode.IsOn || attacker.IsDead || attacker.Player?.Character is not Pippi ||
            attacker.GetCreatureNode()?.Body is not Node2D rig || !rig.HasMethod("begin_signature") ||
            PippiSkillDisplay.AutoActive(rig) ||
            attacker.GetVfxContainer() is not { } layer ||
            !ResourceLoader.Exists(CardStagePath) || GD.Load<PackedScene>(CardStagePath) is not { } packed)
            return null;

        Godot.Collections.Array<Vector2> centers = [];
        Godot.Collections.Array<Vector2> feet = [];
        CanvasItem? receiver = null;
        foreach (var target in targets)
        {
            if (target.GetCreatureNode() is { } creature)
            {
                receiver = centers.Count == 0 ? creature : null;
                centers.Add(creature.VfxSpawnPosition);
                feet.Add(creature.Visuals?.GlobalPosition ?? creature.GlobalPosition);
            }
        }

        var stage = packed.Instantiate<Node2D>();
        if (!stage.HasMethod("begin") || !stage.HasMethod("strike"))
        {
            stage.Free();
            return null;
        }
        layer.AddChildSafely(stage);
        if (style != SignatureAttack.Ooparts)
        {
            Godot.Collections.Array<Vector2> points = [];
            Godot.Collections.Array backLayers = [];
            foreach (var enemy in attacker.CombatState?.HittableEnemies ?? [])
            {
                if (enemy.GetCreatureNode() is not { } node || enemy.GetBackVfxContainer() is not { } rear)
                    continue;
                points.Add(node.VfxSpawnPosition);
                backLayers.Add(rear);
            }
            stage.Call("attach_targets", points, backLayers);
        }
        return new PippiSignatureAttack(rig, stage, style, hitEffect, centers, feet, command, phase,
            focus?.GetCreatureNode()?.VfxSpawnPosition, receiver);
    }

    internal static Node2D? OpenTouchTablet(Creature attacker, int taps)
    {
        if (TestMode.IsOn || attacker.IsDead || attacker.Player?.Character is not Pippi ||
            attacker.GetCreatureNode()?.Body is not Node2D rig || !rig.HasMethod("open_touch_tablet") ||
            PippiSkillDisplay.AutoActive(rig))
            return null;
        return rig.Call("open_touch_tablet", taps).AsGodotObject() as Node2D;
    }

    internal static void SetEndingSpikeRest(Creature attacker, bool waiting)
    {
        if (!TestMode.IsOn && attacker.Player?.Character is Pippi &&
            attacker.GetCreatureNode()?.Body is Node2D rig && rig.HasMethod("set_ending_spike_rest"))
            rig.Call("set_ending_spike_rest", waiting);
    }

    internal static bool IsCasting(Node? node) => node is not null && node.HasMethod("is_signature_casting") &&
        node.Call("is_signature_casting").AsBool();

    internal static void HoldOveraimRecoil(Creature attacker)
    {
        if (!TestMode.IsOn && attacker.GetCreatureNode()?.Body is Node2D rig && rig.HasMethod("hold_stylus_recoil"))
            rig.Call("hold_stylus_recoil");
    }

    internal static bool CompleteOveraim(Creature attacker, bool recoil) =>
        !TestMode.IsOn && attacker.GetCreatureNode()?.Body is Node2D rig &&
        rig.HasMethod("release_traveling_stylus") && rig.Call("release_traveling_stylus", recoil).AsBool();

    // Match the command even for cards that open their presentation before building it.
    // AttackCommand.Results advances once per wave, regardless of the number of enemies.
    internal static void Schedule(AttackCommand command, int count, bool animateEach, float rate,
        float? fastLead, ref float delay)
    {
        if (Current.Value is not { } cast || cast._hitEffect != command.HitVfx ||
            (cast._command != null && cast._command != command) || cast._motion == 0 ||
            !GodotObject.IsInstanceValid(cast._rig)) return;
        cast._command = command;
        var style = cast._style;
        if (style is SignatureAttack.Overaim or SignatureAttack.Touch or SignatureAttack.Approach
            or SignatureAttack.AimLock or SignatureAttack.Ooparts) return;

        float lead, interval;
        if (rate == 1f)
        {
            // The engine already waits 200 ms after a normal hit. OnlyPlayAnimOnce
            // skips the next windup, so supply just the missing part of each beat.
            float extra = animateEach || count <= 1 ? 0 : count switch
            {
                > 24 => 0,
                >= 13 => .055f,
                >= 9 => .09f,
                >= 6 => .125f,
                _ when style is SignatureAttack.Rapid or SignatureAttack.FingerSwitch => .16f,
                _ => .21f
            };
            var windup = style switch
            {
                SignatureAttack.Jump or SignatureAttack.BigBlack or SignatureAttack.HardRock
                    or SignatureAttack.EndingSpike or SignatureAttack.Yomi or SignatureAttack.FullScreenJump => .46f,
                SignatureAttack.FingerSwitch or SignatureAttack.Rapid or SignatureAttack.Stream => .36f,
                _ => .41f
            };
            if (extra > 0) command.WithWaitBeforeHit(0, extra);
            delay = Math.Max(delay, windup - extra);
            lead = delay + extra;
            interval = .2f + extra + (animateEach ? delay : 0);
        }
        else
        {
            // Native fast and instant, plus the optional Pippi speed-up, keep their own waits.
            lead = fastLead ?? Math.Min(.25f, delay * .5f);
            interval = fastLead.HasValue ? 0 : .1f + (animateEach ? lead : 0);
        }
        if (cast._rig.HasMethod("time_signature"))
            cast._rig.Call("time_signature", cast._motion, lead * rate, interval * rate, count);
        if (GodotObject.IsInstanceValid(cast._stage) && cast._stage.HasMethod("time_attack"))
            cast._stage.Call("time_attack", lead * rate, interval * rate);
    }

    private void Impact(Vector2 position)
    {
        // The native damage VFX call occurs at the resolved target, including random and redirected hits.
        _localHits.Add(position);
        if (_localHits.Count > 24)
            _localHits.RemoveAt(0);
        int beat = _phase + (_command?.Results.Count() ?? _contacts);
        _contacts++;
        if (GodotObject.IsInstanceValid(_rig))
        {
            if (_throwsStylus && !_queuedStylusImpact && GodotObject.IsInstanceValid(_stage) &&
                _rig.HasMethod("queue_stylus_impact") &&
                _rig.Call("queue_stylus_impact", _motion, position, beat, _stage).AsBool())
            {
                _queuedStylusImpact = true;
                return;
            }
            if (_motion != 0)
                _rig.Call("strike_signature", _motion, position, beat);
            else if (_rig.HasMethod("bounce_signature_stylus"))
                _rig.Call("bounce_signature_stylus", position);
        }
        if (GodotObject.IsInstanceValid(_stage))
            _stage.Call("strike", position, beat);
    }

    public void Dispose()
    {
        if (Current.Value == this)
            Current.Value = _previous;
        if (_motion != 0 && GodotObject.IsInstanceValid(_rig))
            _rig.Call("finish_signature", _motion);
        if (!_queuedStylusImpact && GodotObject.IsInstanceValid(_stage))
            _stage.Call("finish");
    }

    [HarmonyPatch(typeof(VfxCmd), nameof(VfxCmd.PlayVfx))]
    [HarmonyPrefix]
    private static bool PaintHit(Vector2 __0, string __1)
    {
        if (Current.Value is not { } sequence || __1 != sequence._hitEffect)
            return true;

        sequence.Impact(__0);
        return false;
    }

    [HarmonyPatch(typeof(NHitSparkVfx), nameof(NHitSparkVfx.Create))]
    [HarmonyPostfix]
    private static void ToneSparks(Creature __0, NHitSparkVfx? __result)
    {
        if (Current.Value is not { } sequence || __result is null || __0.Player is not null ||
            __0.GetCreatureNode() is not { } node)
            return;

        Vector2 position = node.VfxSpawnPosition;
        int hit = sequence._localHits.FindIndex(point => point.DistanceSquaredTo(position) < 32 * 32);
        if (hit < 0)
            return;
        sequence._localHits.RemoveAt(hit);
        var tint = __result.Modulate;
        tint.A = 0f;
        __result.Modulate = tint;
    }
}
