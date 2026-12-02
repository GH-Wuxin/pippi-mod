using System.Runtime.CompilerServices;
using Godot;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Cards;
using Pippi.PippiCode.Character;

namespace Pippi.PippiCode.Act4;

internal static class PpyPresentation
{
    private const string SoundRoot = MainFile.ResPath + "/audio/act4/";
    private const string Glow = "Pippi300Glow";
    private static readonly Color Rose = new("f684aa");
    private static readonly Color Blue = new("80dfff");
    private static readonly Color Gold = new("ffcf8d");
    private static readonly Color Crimson = new("ff7089");
    private static WeakReference<ShaderMaterial>? _settings;
    private static readonly Dictionary<string, AudioStream> Sounds = [];
    private static readonly ConditionalWeakTable<Sprite2D, ActorMotion> Motions = new();
    private static readonly Beat[] Fall =
    [
        new("fall_01", 0, 0, 0.065, 2),
        new("fall_02", 3, 0, 0.062, 1),
        new("fall_03", 5, 0, 0.052, 1),
        new("fall_04", 6, 0, 0.048),
        new("fall_05", 7, 0, 0.051),
        new("fall_06", 8, 0, 0.053),
        new("fall_07", 8, 0, 0.066),
        new("fall_08", 8, 0, 0.078, Sound: "fall"),
        new("fall_09", 8, 0, 0.075),
        new("fall_10", 8, 0, 0.11)
    ];
    private static readonly Beat[] Rise =
    [
        new("rise_01", 8, 0, 0.072),
        new("rise_02", 8, 0, 0.087),
        new("rise_03", 8, 0, 0.075),
        new("rise_04", 8, 0, 0.066),
        new("rise_05", 8, 0, 0.061),
        new("rise_06", 8, 0, 0.062),
        new("rise_07", 7, 0, 0.057),
        new("rise_08", 5, 0, 0.064),
        new("rise_09", 2, 0, 0.075),
        new("rise_10", 0, 0, 0.105)
    ];
    internal static string GroundedPose => Fall[^1].Art;
    private static readonly string[] CombatCels = ["idle", "ready_headset", "brace", "wind",
        "strike_mid", "follow", "brace_in", "tap", "surprise", "hurt", "low_hp", "smirk", "command", "read", "lift", "call"];
    private static readonly string[] EscapeCels = ["idle", GroundedPose, "surprise", "smirk", "pivot",
        "run_1", "run_2", "run_3", "run_4"];
    internal static IEnumerable<string> CombatArt => CombatCels.Concat(Fall.Select(beat => beat.Art))
        .Concat(Rise.Select(beat => beat.Art)).Select(CelPath);
    internal static IEnumerable<string> EscapeArt => EscapeCels.Concat(Rise.Select(beat => beat.Art)).Select(CelPath);
    private static string CelPath(string cel) => PippiFourthAct.Images + "ppy_" + cel + ".png";

    private static Node2D? Actor(Ppy ppy) => ppy.Creature.GetCreatureNode()?.Visuals.GetNodeOrNull<Node2D>("%Visuals");
    private static Sprite2D? Figure(Node2D actor) => actor.GetNodeOrNull<Sprite2D>("Body");

    internal static void Initialize(Ppy ppy)
    {
        if (Actor(ppy) is { } actor && Figure(actor) is { } figure && figure.IsInsideTree())
            Motions.GetValue(figure, sprite => new ActorMotion(sprite)).Rest(Idle(ppy));
    }

    internal static Task Replay(Ppy ppy, CardModel card)
    {
        if (Actor(ppy) is { } actor && NCard.Create(card) is { } face)
        {
            actor.AddChild(face);
            face.Position = new Vector2(-72, -406);
            face.Scale = Vector2.One * 0.42f;
            face.MouseFilter = Control.MouseFilterEnum.Ignore;
            var tween = face.CreateTween();
            tween.TweenProperty(face, "position:y", -425f, 0.26).SetEase(Tween.EaseType.Out);
            tween.Parallel().TweenProperty(face, "modulate:a", 0f, 0.25).SetDelay(0.10);
            tween.TweenCallback(Callable.From(face.QueueFree));
        }
        return Move(ppy, "replay");
    }

    internal static void RegisterSettings(ShaderMaterial material) => _settings = new(material);

    internal static void SettingsFeedback(Player player, string cue)
    {
        if (LocalContext.GetMe(player.RunState) != player)
            return;
        if (_settings != null && _settings.TryGetTarget(out var material) && GodotObject.IsInstanceValid(material))
        {
            switch (cue)
            {
                case "map_large": material.SetShaderParameter("drawing_area", 1f); break;
                case "map_small": material.SetShaderParameter("drawing_area", -1f); break;
                case "loud": material.SetShaderParameter("volume_degree", 1f); break;
                case "quiet": material.SetShaderParameter("volume_degree", -1f); break;
                case "dark": material.SetShaderParameter("projector", -1f); break;
                case "bright": material.SetShaderParameter("projector", 1f); break;
                case "jumps": material.SetShaderParameter("demo", 1f); break;
                case "streams": material.SetShaderParameter("demo", 2f); break;
            }
        }
        Play(cue switch { "loud" => "loud", "quiet" => "quiet", "streams" => "stream", "save" => "save", _ => "select" });
    }

    internal static void MarkCard(CardModel card, bool enabled)
    {
        if (NCard.FindOnTable(card, MegaCrit.Sts2.Core.Entities.Cards.PileType.Hand) is not { } face)
            return;
        var old = face.GetNodeOrNull<Panel>(Glow);
        if (!enabled)
        {
            old?.QueueFree();
            return;
        }
        if (old != null)
            return;
        var panel = new Panel { Name = Glow, MouseFilter = Control.MouseFilterEnum.Ignore, ZIndex = 2 };
        var shell = new StyleBoxFlat { BgColor = Colors.Transparent, BorderColor = Blue,
            ShadowColor = new Color(Blue, 0.48f), ShadowSize = 14 };
        shell.SetBorderWidthAll(4);
        shell.SetCornerRadiusAll(16);
        panel.AddThemeStyleboxOverride("panel", shell);
        face.AddChild(panel);
        panel.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        var tween = panel.CreateTween().SetLoops();
        tween.TweenProperty(panel, "modulate:a", 0.51f, 0.43).SetTrans(Tween.TransitionType.Sine);
        tween.TweenProperty(panel, "modulate:a", 1.0f, 0.43).SetTrans(Tween.TransitionType.Sine);
    }

    internal static void ComboDrain(Ppy ppy, Creature player)
    {
        if (Actor(ppy) is not { } actor || player.GetCreatureNode() is not { } from)
            return;
        Vector2 start = actor.ToLocal(from.GlobalPosition + new Vector2(0, -98));
        Vector2 finish = new(0, -245);
        for (int n = 0; n < 3; n++)
        {
            var trail = new Line2D { Width = 3 - n * 0.6f, DefaultColor = new Color(Gold, 0.8f - n * 0.16f),
                Antialiased = true, ZIndex = 5 };
            for (int i = 0; i < 24; i++)
            {
                float p = i / 23f;
                trail.AddPoint(start.Lerp(finish, p) - new Vector2(0, Mathf.Sin(p * Mathf.Pi) * (42 + n * 24)));
            }
            actor.AddChild(trail);
            var taper = trail.CreateTween();
            taper.TweenProperty(trail, "modulate:a", 0f, 0.32).SetDelay(n * 0.042);
            taper.TweenCallback(Callable.From(trail.QueueFree));
        }
        Play("drain");
    }

    internal static void Cue(Ppy ppy, string cue)
    {
        if (Actor(ppy) is not { } actor)
            return;
        if (cue == "spin_tick")
        {
            actor.GetNodeOrNull<PpyStageSpinner>("PpyStageSpinner")?.Bump();
            Play(cue);
            return;
        }
        if (cue == "ban")
            Sweep(actor, new Vector2(25, -110), 260, 3, Blue, 0.27);
        else
            Sweep(actor, new Vector2(12, -230), 72, 3, Blue, 0.21);
        Play(cue);
    }

    internal static async Task Move(Ppy ppy, string motion)
    {
        if (Actor(ppy) is not { } actor || Figure(actor) is not { } figure || !actor.IsInsideTree())
            return;

        var rig = Motions.GetValue(figure, sprite => new ActorMotion(sprite));
        rig.Acting = true;
        Color tint = ppy.Phase switch { 1 => Blue, 2 => Gold, 3 => Crimson, _ => Rose };
        switch (motion)
        {
            case "strike":
                await rig.Perform(new Beat("brace_in", 7, 0, 0.12, 2));
                Sweep(actor, new Vector2(-115, -234), 86, 5, tint, 0.23);
                Play("strike");
                await rig.Perform(new Beat("strike_mid", -21, 0, 0.076, -2));
                return;
            case "stream":
                await rig.Perform(new("command", 2, 0, 0.11, 1), new("tap", -4, -1, 0.10));
                for (int i = 0; i < 4; i++)
                    Sweep(actor, new Vector2(-84 - i * 34, -203 + i * 16), 49 + i * 13, 3, tint, 0.22 + i * 0.06, 0.73f);
                Play("stream");
                return;
            case "heavy":
                await rig.Perform(new("brace_in", 8, 1, 0.095), new("wind", 13, 0, 0.13, 2));
                Sweep(actor, new Vector2(62, -276), 127, 7, tint, 0.42);
                Play("charge");
                await rig.Perform(new Beat("brace_in", 4, -2, 0.09));
                Sweep(actor, new Vector2(-152, -180), 148, 9, tint, 0.35);
                Sweep(actor, new Vector2(-76, -27), 112, 4, Gold, 0.40, 0.32f);
                Play("heavy");
                await rig.Perform(new Beat("follow", -39, 0, 0.082, -3));
                return;
            case "fall":
                await rig.PerformRecovery(Fall);
                return;
            case "rise":
                actor.GetNodeOrNull<PpyStageSpinner>("PpyStageSpinner")?.QueueFree();
                Sweep(actor, new Vector2(0, -10), 140, 5, tint, 0.66, 0.31f);
                Play("rise");
                await rig.PerformRecovery(Rise);
                break;
            case "spin":
                if (actor.GetNodeOrNull<PpyStageSpinner>("PpyStageSpinner") is not { })
                    actor.AddChild(new PpyStageSpinner(ppy) { Name = "PpyStageSpinner", ZIndex = -1 });
                await rig.Perform(new Beat("read", 4, 1, 0.11));
                Play("spin");
                Sweep(actor, new Vector2(8, -314), 116, 3, tint, 0.44, 0.61f);
                await rig.Perform(new Beat("lift", -9, -3, 0.22, -1));
                break;
            case "spin_bonus":
                actor.GetNodeOrNull<PpyStageSpinner>("PpyStageSpinner")?.QueueFree();
                Play("perfect");
                await rig.Perform(new("surprise", 9, -2, 0.095, 3), new("low_hp", 17, 0, 0.18));
                break;
            case "block":
            case "shell":
                await rig.Perform(new Beat("brace_in", 9, 2, 0.094, 1));
                Guard(actor, tint, motion == "shell");
                Play("block");
                await rig.Perform(new Beat("brace", 5, 1, 0.23));
                break;
            case "replay":
                await rig.Perform(new Beat("read", 2, 1, 0.14));
                Sweep(actor, new Vector2(-31, -278), 107, 4, Blue, 0.36, 0.81f);
                Play("select");
                await rig.Perform(new Beat("command", -5, 0, 0.17, -1));
                break;
            case "timing":
                await rig.Perform(new("ready_headset", 1, 0, 0.10), new("command", -3, 0, 0.115));
                Sweep(actor, new Vector2(-22, -280), 87, 4, Blue, 0.29);
                Play("select");
                await rig.Perform(new Beat("tap", -7, 0, 0.09));
                break;
            case "clear":
                await rig.Perform(new Beat("brace_in", 4, 3, 0.10));
                Sweep(actor, new Vector2(0, -181), 130, 4, tint, 0.37);
                Play("save");
                await rig.Perform(new Beat("lift", -3, -2, 0.24));
                break;
            case "cards":
            case "unban":
                await rig.Perform(new Beat("read", 3, 0, 0.13));
                Sweep(actor, new Vector2(-61, -233), 81, 3, tint, 0.24, 0.75f);
                Play(motion == "unban" ? "save" : "select");
                await rig.Perform(new Beat(motion == "unban" ? "tap" : "command", -6, 0, 0.16));
                break;
            default:
                await rig.Perform(new Beat("smirk", -3, 0, 0.17, -1));
                Sweep(actor, new Vector2(15, -236), 78, 3, tint, 0.23);
                Play("select");
                await rig.Perform(new Beat("call", -3, 0, 0.13, -1));
                break;
        }
        rig.Release(Idle(ppy));
    }

    internal static void ReleaseStrike(Ppy ppy, string motion)
    {
        if (Actor(ppy) is not { } actor || Figure(actor) is not { } figure || !Motions.TryGetValue(figure, out var rig))
            return;
        var settle = motion switch
        {
            "stream" => new Beat("read", -2, 0, 0.09),
            "heavy" => new Beat("brace_in", -17, 1, 0.15, -1),
            _ => new Beat("follow", -13, 1, 0.10, -1)
        };
        rig.Release(Idle(ppy), settle);
    }

    internal static void React(Ppy ppy, bool blocked)
    {
        if (!ppy.Creature.IsAlive || ppy.Rising || Actor(ppy) is not { } actor || Figure(actor) is not { } figure)
            return;
        var rig = Motions.GetValue(figure, sprite => new ActorMotion(sprite));
        if (rig.Acting)
            return;
        rig.Recoil(Idle(ppy), blocked);
    }

    private static string Idle(Ppy ppy) => ppy.Creature.GetHpPercentRemaining() <= 0.24
        ? "low_hp"
        : ppy.Phase is 1 or 3 ? "ready_headset" : "idle";

    private static void Pose(Sprite2D figure, string frame, bool right = false)
    {
        if (!GodotObject.IsInstanceValid(figure)) return;
        figure.Texture = GD.Load<Texture2D>(CelPath(frame));
        bool drawnFacingRight = frame is "wind" or "pivot" || frame.StartsWith("run_", StringComparison.Ordinal);
        figure.FlipH = drawnFacingRight != right;
    }

    private readonly record struct Beat(string Art, int X, int Y, double Time, float Rotation = 0, string? Sound = null);

    private sealed class ActorMotion(Sprite2D figure)
    {
        private Tween? _tween;
        internal bool Acting { get; set; }

        private Tween Timeline()
        {
            _tween?.Kill();
            return _tween = figure.CreateTween();
        }

        private void Append(Tween tween, Beat beat)
        {
            tween.TweenCallback(Callable.From(() =>
            {
                Pose(figure, beat.Art);
                if (beat.Sound is { } sound)
                    Play(sound);
            }));
            tween.TweenProperty(figure, "position", new Vector2(beat.X, beat.Y), beat.Time)
                .SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.Out);
            tween.Parallel().TweenProperty(figure, "rotation_degrees", beat.Rotation, beat.Time)
                .SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.InOut);
        }

        internal async Task Perform(params Beat[] beats)
        {
            if (!GodotObject.IsInstanceValid(figure) || !figure.IsInsideTree()) return;
            var tween = Timeline();
            foreach (var beat in beats)
                Append(tween, beat);
            await figure.ToSignal(tween, Tween.SignalName.Finished);
        }

        internal async Task PerformRecovery(IReadOnlyList<Beat> beats)
        {
            foreach (var beat in beats)
            {
                await Perform(beat);
                if (!GodotObject.IsInstanceValid(figure) || !figure.IsInsideTree())
                    return;
                // Leave a process boundary before the next cel so a delayed frame cannot consume two poses.
                await figure.ToSignal(figure.GetTree(), SceneTree.SignalName.ProcessFrame);
            }
        }

        internal void Release(string idle, Beat? settle = null)
        {
            if (!GodotObject.IsInstanceValid(figure) || !figure.IsInsideTree()) return;
            var tween = Timeline();
            if (settle is { } beat)
                Append(tween, beat);
            tween.TweenProperty(figure, "position", Vector2.Zero, 0.12)
                .SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.InOut);
            tween.Parallel().TweenProperty(figure, "rotation_degrees", 0f, 0.12);
            tween.TweenCallback(Callable.From(() => Rest(idle)));
        }

        internal void Recoil(string idle, bool blocked)
        {
            Acting = true;
            var tween = Timeline();
            Append(tween, blocked ? new("brace_in", 6, 1, 0.095, 1) : new("hurt", 12, 1, 0.095, 3));
            Append(tween, new(idle, 0, 0, 0.16));
            tween.TweenCallback(Callable.From(() => Rest(idle)));
        }

        internal void Rest(string idle)
        {
            if (!GodotObject.IsInstanceValid(figure) || !figure.IsInsideTree()) return;
            Pose(figure, idle);
            Acting = false;
            var tween = _tween = figure.CreateTween().SetLoops();
            tween.TweenProperty(figure, "rotation_degrees", -0.33f, 1.33)
                .SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.InOut);
            tween.TweenProperty(figure, "rotation_degrees", 0f, 1.27)
                .SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.InOut);
        }
    }

    private static void Sweep(Node2D actor, Vector2 at, float radius, float width, Color color, double seconds, float aspect = 1f)
    {
        var arc = new Line2D { Position = at, Width = width, DefaultColor = color, Antialiased = true, ZIndex = 4 };
        for (int i = 0; i <= 60; i++)
        {
            float angle = 0.48f + i * Mathf.Tau / 68;
            arc.AddPoint(new Vector2(Mathf.Cos(angle) * radius, Mathf.Sin(angle) * radius * aspect));
        }
        actor.AddChild(arc);
        var tween = arc.CreateTween().SetParallel();
        tween.TweenProperty(arc, "scale", Vector2.One * 1.28f, seconds).SetTrans(Tween.TransitionType.Quad);
        tween.TweenProperty(arc, "rotation", -0.46f, seconds);
        tween.TweenProperty(arc, "modulate:a", 0f, seconds).SetEase(Tween.EaseType.In);
        tween.Chain().TweenCallback(Callable.From(arc.QueueFree));
    }

    private static void Guard(Node2D actor, Color tint, bool shell)
    {
        var shield = new Polygon2D
        {
            Polygon = [new(-95, -282), new(0, -354), new(95, -282), new(114, -122),
                new(0, -46), new(-114, -122)],
            Color = new Color(tint, shell ? 0.20f : 0.32f), Antialiased = true, ZIndex = 1
        };
        actor.AddChild(shield);
        var edge = new Line2D { DefaultColor = new Color(tint, 0.81f), Width = 5, Antialiased = true, Closed = true };
        edge.Points = shield.Polygon;
        shield.AddChild(edge);
        shield.Position = new Vector2(0, 83);
        var tween = shield.CreateTween().SetParallel();
        tween.TweenProperty(shield, "position:y", 0f, 0.20).SetTrans(Tween.TransitionType.Cubic);
        tween.TweenProperty(shield, "modulate:a", 0f, shell ? 0.48 : 0.64).SetDelay(0.22);
        tween.Chain().TweenCallback(Callable.From(shield.QueueFree));
    }

    internal static void Play(string cue)
    {
        var tree = Engine.GetMainLoop() as SceneTree;
        if (tree == null || OS.HasFeature("headless"))
            return;
        if (!Sounds.TryGetValue(cue, out var sound))
        {
            string path = SoundRoot + cue + ".wav";
            if (!ResourceLoader.Exists(path))
                return;
            Sounds[cue] = sound = GD.Load<AudioStream>(path);
        }
        var output = new AudioStreamPlayer { Stream = sound, VolumeDb = -9, Bus = BeatmapSfxBus.GetOrCreate() };
        tree.Root.AddChild(output);
        output.Finished += output.QueueFree;
        output.Play();
    }

    private static Sprite2D? DialogueFigure(Creature ppy) =>
        ppy.GetCreatureNode()?.Visuals.GetNodeOrNull<Sprite2D>("Visuals/Body");

    internal static void SetDialoguePose(Creature ppy, string cel)
    {
        if (DialogueFigure(ppy) is { } figure)
            Pose(figure, cel);
    }

    internal static async Task Escape(Creature ppy, bool fromFloor)
    {
        if (DialogueFigure(ppy) is not { } figure || !figure.IsInsideTree())
            return;

        if (fromFloor)
            await Motions.GetValue(figure, sprite => new ActorMotion(sprite)).PerformRecovery(Rise);

        if (!GodotObject.IsInstanceValid(figure) || !figure.IsInsideTree())
            return;
        var start = figure.Position;
        var canvas = figure.GetGlobalTransformWithCanvas();
        float distance = Math.Max(350f, (figure.GetViewportRect().End.X - canvas.Origin.X + 135f) /
            Math.Max(0.25f, canvas.X.Length() / figure.Scale.X));
        var tween = figure.CreateTween();
        tween.TweenCallback(Callable.From(() => Pose(figure, "pivot", right: true)));
        tween.TweenProperty(figure, "position:x", start.X + 23f, 0.18)
            .SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.In);
        tween.TweenCallback(Callable.From(() => Play("run")));

        const int stepCount = 12;
        for (int i = 0; i < stepCount; i++)
        {
            int step = i % 4 + 1;
            string frame = $"run_{step}";
            double duration = step == 1 ? 0.093 : 0.077;
            tween.TweenCallback(Callable.From(() => Pose(figure, frame, right: true)));
            tween.TweenProperty(figure, "position:x", start.X + 23 + distance * (i + 1) / stepCount, duration);
            tween.Parallel().TweenProperty(figure, "position:y", start.Y - (step is 2 or 4 ? 7f : 0f), duration)
                .SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.InOut);
        }
        tween.TweenCallback(Callable.From(figure.Hide));
        await figure.ToSignal(tween, Tween.SignalName.Finished);
    }
}

internal sealed partial class PpyStageSpinner(Ppy ppy) : Node2D
{
    private float _angle;
    private float _pulse;
    internal void Bump() => _pulse = 1;

    public override void _Process(double delta)
    {
        if (!ppy.IsSpinning || !ppy.Creature.IsAlive)
        {
            QueueFree();
            return;
        }
        _pulse = Mathf.MoveToward(_pulse, 0, (float)delta * 3);
        _angle += (float)delta * (1.7f + 0.62f * ppy.SpinCircles);
        QueueRedraw();
    }

    public override void _Draw()
    {
        var points = new Vector2[121];
        var center = new Vector2(-35, -8);
        for (int i = 0; i < points.Length; i++)
        {
            float angle = i * Mathf.Tau / 120;
            points[i] = center + new Vector2(Mathf.Cos(angle) * 185, Mathf.Sin(angle) * 37);
        }
        DrawPolyline(points, new Color(1f, 0.67f, 0.45f, 0.30f + 0.32f * _pulse), 4, true);
        for (int q = 0; q < 4; q++)
        {
            for (int i = 0; i < 24; i++)
            {
                float a = _angle + q * Mathf.Tau / 4 + i * 0.047f;
                float b = a + 0.047f;
                DrawLine(center + new Vector2(Mathf.Cos(a) * 161, Mathf.Sin(a) * 31),
                    center + new Vector2(Mathf.Cos(b) * 161, Mathf.Sin(b) * 31),
                    q < ppy.SpinCircles ? new Color("ffcb95") : new Color(0.90f, 0.53f, 0.66f, 0.26f), 5, true);
            }
        }
    }
}
