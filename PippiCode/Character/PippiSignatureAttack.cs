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
    private const string StagePath = MainFile.ResPath + "/scenes/vfx/pippi_signature_stage.tscn";
    internal const string CardStagePath = MainFile.ResPath + "/scenes/vfx/pippi_card_stage.tscn";
    private static readonly AsyncLocal<PippiSignatureAttack?> Current = new();

    private readonly PippiSignatureAttack? _previous;
    private readonly Node2D _rig;
    private readonly Node2D _stage;
    private readonly int _motion;
    private readonly string _hitEffect;
    private readonly float _sparkOpacity;
    private readonly List<Vector2> _localHits = [];
    private readonly AttackCommand? _command;
    private readonly int _phase;
    private readonly bool _painted;
    private readonly bool _throwsStylus;
    private bool _queuedStylusImpact;

    private PippiSignatureAttack(Node2D rig, Node2D stage, SignatureAttack style, string hitEffect,
        Godot.Collections.Array<Vector2> centers, Godot.Collections.Array<Vector2> feet,
        AttackCommand? command, int phase, Vector2? focus)
    {
        _rig = rig;
        _stage = stage;
        _hitEffect = hitEffect;
        _painted = HasPaintedStage(style);
        _throwsStylus = style is SignatureAttack.Overaim or SignatureAttack.OveraimBounce;
        _command = command;
        _sparkOpacity = style switch
        {
            SignatureAttack.BigBlack => 0.33f,
            SignatureAttack.Flashlight => 0.21f,
            SignatureAttack.Stream => 0.38f,
            >= SignatureAttack.Touch => 0.43f,
            _ => 1f
        };
        _motion = style == SignatureAttack.OveraimBounce ? 0 : rig.Call("begin_signature", (int)style, phase).AsInt32();
        if (style == SignatureAttack.Overaim && centers.Count > 0 && rig.HasMethod("aim_signature"))
            rig.Call("aim_signature", _motion, centers[0]);
        _phase = style == SignatureAttack.Strike ? rig.Call("signature_variant").AsInt32() : phase;
        if (_painted)
            stage.Call("begin", (int)style, rig.GlobalPosition, centers, feet, _phase, rig);
        else
            stage.Call("begin", (int)style, rig.GlobalPosition, centers, feet, phase, rig, focus ?? Vector2.Zero, focus.HasValue);
        _previous = Current.Value;
        Current.Value = this;
    }

    internal static PippiSignatureAttack? Begin(Creature attacker, SignatureAttack style,
        string hitEffect, IEnumerable<Creature> targets, AttackCommand? command = null, int phase = 0,
        CardModel? source = null, Creature? focus = null)
    {
        string path = HasPaintedStage(style) ? CardStagePath : StagePath;
        if (TestMode.IsOn || attacker.IsDead || attacker.Player?.Character is not Pippi ||
            attacker.GetCreatureNode()?.Body is not Node2D rig || !rig.HasMethod("begin_signature") ||
            attacker.GetVfxContainer() is not { } layer ||
            !ResourceLoader.Exists(path) || GD.Load<PackedScene>(path) is not { } packed)
            return null;

        Godot.Collections.Array<Vector2> centers = [];
        Godot.Collections.Array<Vector2> feet = [];
        foreach (var target in targets)
        {
            if (target.GetCreatureNode() is { } creature)
            {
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
        if (PippiPowerDisplay.SuddenDeathReplayStage(attacker, source) is { } echo &&
            stage.HasSignal("painted_contact") && echo.HasMethod("sudden_contact"))
            stage.Connect("painted_contact", new Callable(echo, "sudden_contact"));
        return new PippiSignatureAttack(rig, stage, style, hitEffect, centers, feet, command, phase,
            focus?.GetCreatureNode()?.VfxSpawnPosition);
    }

    private static bool HasPaintedStage(SignatureAttack style) =>
        style is SignatureAttack.Approach or >= SignatureAttack.Touch;

    internal static Node2D? OpenTouchTablet(Creature attacker, int taps)
    {
        if (TestMode.IsOn || attacker.IsDead || attacker.Player?.Character is not Pippi ||
            attacker.GetCreatureNode()?.Body is not Node2D rig || !rig.HasMethod("open_touch_tablet"))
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

    private void Impact(Vector2 position)
    {
        // The native damage VFX call occurs at the resolved target, including random and redirected hits.
        if (_sparkOpacity < 1)
        {
            _localHits.Add(position);
            if (_localHits.Count > 24)
                _localHits.RemoveAt(0);
        }
        int beat = _painted ? _phase + (_command?.Results.Count() ?? 0) : -1;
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
        {
            if (_painted)
                _stage.Call("strike", position, beat);
            else
                _stage.Call("strike", position);
        }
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
        if (Current.Value is not { _painted: true } sequence || __1 != sequence._hitEffect)
            return true;

        sequence.Impact(__0);
        return false;
    }

    [HarmonyPatch(typeof(VfxCmd), nameof(VfxCmd.PlayVfx))]
    [HarmonyPostfix]
    private static void OnHit(Vector2 __0, string __1)
    {
        if (Current.Value is { _painted: false } sequence && __1 == sequence._hitEffect)
            sequence.Impact(__0);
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
        tint.A *= sequence._sparkOpacity;
        __result.Modulate = tint;
    }
}
