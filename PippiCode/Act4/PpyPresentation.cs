using Godot;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Cards;
using MegaCrit.Sts2.Core.Nodes.Screens;
using MegaCrit.Sts2.Core.Nodes.Screens.Capstones;
using Pippi.PippiCode.Character;

namespace Pippi.PippiCode.Act4;

internal static class PpyPresentation
{
    private const string SoundRoot = MainFile.ResPath + "/audio/act4/";
    private const string StagePath = MainFile.ResPath + "/scenes/act4/ppy_performance.tscn";
    private static WeakReference<ShaderMaterial>? _settings;
    private static readonly Dictionary<string, AudioStream> Sounds = [];
    private static readonly double[] RiseTimes = [0.072, 0.087, 0.075, 0.066, 0.061, 0.062, 0.057, 0.064, 0.075, 0.105];
    internal const string GroundedPose = "fall_10";
    private static readonly string[] Sheets = ["weight", "downbeat", "turn", "aim", "arc", "conduct", "cross", "jab", "keys", "return", "shift", "slam", "throw", "ward", "impacts", "instruments", "carapace"];
    private static readonly string[] EscapeCels = ["idle", GroundedPose, "surprise", "smirk", "pivot",
        "run_1", "run_2", "run_3", "run_4"];
    private static IEnumerable<string> Sequence(string name) =>
        Enumerable.Range(1, 10).Select(i => CelPath($"{name}_{i:00}"));
    internal static IEnumerable<string> CombatArt => Sequence("fall").Concat(Sequence("rise"))
        .Concat(Sheets.Select(name => PippiFourthAct.Images + "performance/" + name + ".png"))
        .Concat(EscapeArt).Append(StagePath);
    internal static IEnumerable<string> EscapeArt => EscapeCels.Select(CelPath).Concat(Sequence("rise"));
    private static string CelPath(string cel) => PippiFourthAct.Images + "ppy_" + cel + ".png";

    private static Node2D? Actor(Ppy ppy) => ppy.Creature.GetCreatureNode()?.Visuals.GetNodeOrNull<Node2D>("%Visuals");

    private static Node2D? Stage(Ppy ppy)
    {
        if (Actor(ppy) is not { } actor || !actor.IsInsideTree())
            return null;
        if (actor.GetNodeOrNull<Node2D>("PpyPerformance") is { } current)
            return current;
        if (actor.GetNodeOrNull<Sprite2D>("Body") is not { } sprite ||
            GD.Load<PackedScene>(StagePath) is not { } scene)
            return null;
        var stage = scene.Instantiate<Node2D>();
        BindScoreAudio(stage);
        actor.AddChild(stage);
        stage.Call("setup", sprite, ppy.Phase, Low(ppy), ppy.LightBoss);
        FollowPileScreens(actor);
        return stage;
    }

    // A pile uses a translucent backstop. Hide only our artwork while it
    // is open, even if another mod changes combat depth or backstop opacity.
    private static void FollowPileScreens(Node2D actor)
    {
        if (NCapstoneContainer.Instance is not { } screens) return;
        bool hiddenHere = false;
        void Refresh()
        {
            if (screens.CurrentCapstoneScreen is NCardPileScreen or NDeckViewScreen)
            {
                if (!actor.Visible) return;
                hiddenHere = true;
                actor.Hide();
            }
            else if (hiddenHere)
            {
                hiddenHere = false;
                actor.Show();
            }
        }
        screens.Changed += Refresh;
        actor.TreeExiting += () =>
        {
            if (GodotObject.IsInstanceValid(screens)) screens.Changed -= Refresh;
        };
        Refresh();
    }

    private static bool Low(Ppy ppy) => ppy.Creature.GetHpPercentRemaining() <= 0.24;
    internal static void Initialize(Ppy ppy) => _ = Stage(ppy);
    internal static bool HasStage(Ppy ppy) => Stage(ppy) != null;

    // A replacement action or room exit must also release the old wait. A killed
    // Tween never emits Finished, which matters for counters during a multi-hit.
    internal static async Task Move(Ppy ppy, string motion, int segments = 0)
    {
        if (Stage(ppy) is not { } stage)
            return;
        // Project the local lane in the live combat scene. Other receivers still
        // get their own contacts (including the case where we are spectating).
        if (segments > 0 && ppy.Creature.CombatState is { } combat)
        {
            var lane = LocalContext.GetMe(combat)?.Creature;
            if (lane is not { IsAlive: true }) lane = combat.Players.FirstOrDefault(p => p.Creature.IsAlive)?.Creature;
            if (lane?.GetCreatureNode() is { } node)
                stage.Call("focus_target", stage.ToLocal(node.VfxSpawnPosition));
        }
        long id = stage.Call("begin_move", motion, ppy.Phase, Low(ppy), segments).AsInt64();
        SceneTree tree = stage.GetTree();
        while (GodotObject.IsInstanceValid(stage) && stage.IsInsideTree() &&
               stage.Call("waiting", id).AsBool())
            await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
    }

    internal static void Beat(Ppy ppy, int index, int total) => Stage(ppy)?.Call("beat", index, total);
    internal static void ReleaseStrike(Ppy ppy) => Stage(ppy)?.Call("release_strike", Low(ppy));

    internal static void Contact(Ppy ppy, Creature target)
    {
        if (target.GetCreatureNode() is { } node && Stage(ppy) is { } stage)
            stage.Call("contact", stage.ToLocal(node.VfxSpawnPosition),
                stage.ToLocal(node.Visuals?.GlobalPosition ?? node.GlobalPosition));
    }

    internal static void Send(Ppy ppy, Creature target, string effect, int index = 0)
    {
        if (target.GetCreatureNode() is { } node && Stage(ppy) is { } stage)
            stage.Call("send", effect, stage.ToLocal(node.VfxSpawnPosition), index);
    }

    internal static void Read(Ppy ppy, Player player)
    {
        if (Stage(ppy) is not { } stage || !LocalContext.IsMe(player) || player.PlayerCombatState == null) return;
        stage.Call("cue", "read", 0);
        int i = 0;
        foreach (var card in player.PlayerCombatState.Hand.Cards)
        {
            if (card.EnergyCost.CostsX || card.EnergyCost.GetWithModifiers(CostModifiers.All) < 1 ||
                NCard.FindOnTable(card, PileType.Hand)?.GetNodeOrNull<Control>("%EnergyLabel") is not { } cost)
                continue;
            var mark = new Sprite2D { Texture = GD.Load<Texture2D>(PippiFourthAct.Images + "reading.svg"),
                Position = cost.Size * .5f + new Vector2(34, -10), ZIndex = 4, Scale = Vector2.One * .22f,
                Modulate = Colors.Transparent };
            cost.AddChild(mark);
            var tween = mark.CreateTween();
            tween.TweenInterval(.025 * i++);
            tween.TweenProperty(mark, "modulate", Colors.White, .075);
            tween.Parallel().TweenProperty(mark, "scale", Vector2.One * .64f, .12).SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out);
            tween.TweenProperty(mark, "position:y", mark.Position.Y - 42f, .36).SetTrans(Tween.TransitionType.Sine);
            tween.Parallel().TweenProperty(mark, "modulate:a", 0f, .25).SetDelay(.11);
            tween.TweenCallback(Callable.From(mark.QueueFree));
        }
    }

    internal static void Lift(Ppy ppy, PowerModel power, bool spin)
    {
        if (Stage(ppy) is not { } stage || power.Owner.GetCreatureNode() is not { } target) return;
        var origin = PippiPowerDisplay.Icon(power) is { } icon
            ? stage.GetGlobalTransformWithCanvas().AffineInverse() * (icon.GetGlobalTransformWithCanvas() * (icon.Size * .5f))
            : stage.ToLocal(target.VfxSpawnPosition);
        if (power.Icon is { } texture) stage.Call("lift_effect", texture, origin, spin);
    }

    internal static void ComboDrain(Ppy ppy, Creature player) => Send(ppy, player, "drain");

    internal static void Cue(Ppy ppy, string cue, int? count = null) =>
        Stage(ppy)?.Call("cue", cue, count ?? (ppy.IsSpinning ? ppy.SpinCircles : 0));

    internal static void GrowMaxHp(Ppy ppy, int gain)
    {
        if (Stage(ppy) is not { } stage) return;
        var target = Vector2.Zero;
        if (Difficulty.HiddenBlockHud.BarFor(ppy.Creature) is { } bar && bar.IsVisibleInTree())
            target = stage.GetGlobalTransformWithCanvas().AffineInverse() *
                (bar.GetGlobalTransformWithCanvas() * new Vector2(bar.Size.X * .5f, 0));
        stage.Call("grow_max_hp", gain, target);
    }

    internal static void React(Ppy ppy, bool blocked)
    {
        if (ppy.Creature.IsAlive && !ppy.Rising)
            Stage(ppy)?.Call("react", blocked, Low(ppy));
    }

    internal static void WatchShell(Ppy ppy, HardenedShellPower shell)
    {
        if (Stage(ppy) is not { } stage) return;
        void Update()
        {
            if (GodotObject.IsInstanceValid(stage) && stage.IsInsideTree())
                stage.Call("armor", (float)shell.DisplayAmount / Math.Max(1, shell.Amount));
        }
        void Remove()
        {
            if (GodotObject.IsInstanceValid(stage))
                stage.Call("armor", -1f);
            Detach();
        }
        void Detach()
        {
            shell.DisplayAmountChanged -= Update;
            shell.Removed -= Remove;
            if (GodotObject.IsInstanceValid(stage))
                stage.TreeExiting -= Detach;
        }
        stage.TreeExiting += Detach;
        shell.DisplayAmountChanged += Update;
        shell.Removed += Remove;
        Update();
    }

    internal static void Penalize(Ppy ppy, Player player, ModelId id)
    {
        Send(ppy, player.Creature, "penalty");
        if (LocalContext.GetMe(player.RunState) != player) return;
        var card = player.PlayerCombatState?.AllPiles.SelectMany(pile => pile.Cards).FirstOrDefault(c => c.Id == id);
        if (card != null) ShowCard(ppy, card, true);
    }

    internal static Task Replay(Ppy ppy, CardModel card, int segments)
    {
        ShowCard(ppy, card, false);
        return segments == 0 ? Move(ppy, "empty") : Move(ppy, "replay", segments);
    }

    private static void ShowCard(Ppy ppy, CardModel card, bool penalty)
    {
        if (Stage(ppy) is { } stage && NCard.Create(card) is { } face)
        {
            stage.AddChild(face);
            face.MouseFilter = Control.MouseFilterEnum.Ignore;
            if (penalty) stage.Call("send", "seal_preview", Vector2.Zero, 0);
            face.Position = new Vector2(-237, -309);
            face.Scale = Vector2.One * 0.22f;
            face.RotationDegrees = 12;
            var tween = face.CreateTween();
            tween.SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);
            tween.TweenProperty(face, "position", new Vector2(-300, -356), 0.30);
            tween.Parallel().TweenProperty(face, "scale", Vector2.One * 0.59f, 0.30);
            tween.Parallel().TweenProperty(face, "rotation_degrees", -5f, 0.30);
            if (penalty)
                tween.TweenProperty(face, "modulate", new Color(1f, .34f, .44f), .19);
            tween.TweenInterval(0.26);
            tween.TweenProperty(face, "position:x", -425f, 0.23);
            tween.Parallel().TweenProperty(face, "modulate:a", 0f, 0.22);
            tween.TweenCallback(Callable.From(face.QueueFree));
        }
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

    private static void Pose(Sprite2D figure, string frame, bool right = false)
    {
        if (!GodotObject.IsInstanceValid(figure)) return;
        figure.Texture = GD.Load<Texture2D>(CelPath(frame));
        bool drawnFacingRight = frame is "wind" or "pivot" || frame.StartsWith("run_", StringComparison.Ordinal);
        figure.FlipH = drawnFacingRight != right;
    }

    internal static void Play(string cue) => PlaySound(cue, 1f, -9f);

    // Combat samples belong to the actor, not the global settings sound bank.
    // Only the soft moving bed is cut at a gear change; strokes ring out naturally.
    private static void BindScoreAudio(Node2D stage)
    {
        var wheel = new List<AudioStreamPlayer>();
        stage.Connect("stop_wheel", Callable.From(() =>
        {
            foreach (var voice in wheel)
            {
                if (!GodotObject.IsInstanceValid(voice) || voice.IsQueuedForDeletion()) continue;
                voice.Stop();
                voice.QueueFree(); // Stop never emits Finished.
            }
            wheel.Clear();
        }));
        stage.Connect("sound", Callable.From<string>(cue =>
        {
            if (PlaySound("score/" + cue, 1f, -9f, stage) is not { } voice) return;
            if (cue is "wheel_soft_l" or "wheel_soft_r" or "wheel_fast_l" or "wheel_fast_r")
            {
                wheel.Add(voice);
                voice.Finished += () => wheel.Remove(voice);
            }
        }));
    }

    private static AudioStreamPlayer? PlaySound(string cue, float pitch, float volume, Node? owner = null)
    {
        var tree = Engine.GetMainLoop() as SceneTree;
        if (tree == null || OS.HasFeature("headless"))
            return null;
        if (!Sounds.TryGetValue(cue, out var sound))
        {
            string path = SoundRoot + cue + ".wav";
            if (!ResourceLoader.Exists(path) || GD.Load<AudioStream>(path) is not { } loaded)
                return null;
            Sounds[cue] = sound = loaded;
        }
        var output = new AudioStreamPlayer { Stream = sound, PitchScale = pitch, VolumeDb = volume, Bus = BeatmapSfxBus.GetOrCreate() };
        (owner ?? tree.Root).AddChild(output);
        output.Finished += output.QueueFree;
        output.Play();
        return output;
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
        {
            var tree = figure.GetTree();
            for (int i = 0; i < RiseTimes.Length; i++)
            {
                if (!GodotObject.IsInstanceValid(figure) || !figure.IsInsideTree())
                    return;
                Pose(figure, $"rise_{i + 1:00}");
                await tree.ToSignal(tree.CreateTimer(RiseTimes[i]), SceneTreeTimer.SignalName.Timeout);
            }
        }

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
