using Godot;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.TestSupport;
using Pippi.PippiCode.Powers;

namespace Pippi.PippiCode.Character;

internal static class PartyVisuals
{
    private const string Images = MainFile.ResPath + "/images/";
    private static readonly Color[] ColorsBySeat = [new("ff66aa"), new("54e4ff"), new("ffcd53"), new("a2ff59")];
    private static Node? Canvas => TestMode.IsOn ? null : NCombatRoom.Instance?.CombatVfxContainer;

    private static void Sound(Node parent, string name, float volume)
    {
        var stream = GD.Load<AudioStream>(MainFile.ResPath + "/audio/party/" + name + ".wav");
        if (stream == null) return;
        var player = new AudioStreamPlayer { Stream = stream, Bus = BeatmapSfxBus.GetOrCreate(), VolumeDb = volume };
        parent.AddChild(player);
        player.Finished += player.QueueFree;
        player.Play();
    }

    // This layer only reads the synchronized turn and energy values.
    internal static void Attach(ICombatState combat)
    {
        if (Canvas is not { } parent || parent.HasNode("PippiParty")) return;
        var layer = new Node2D { Name = "PippiParty", ZIndex = 3 };
        parent.AddChild(layer);
        var seats = combat.Players.Select(p => (Player: p, Arrow: Icon("tag_co_op"), Check: Icon("ready"))).ToArray();
        var tree = layer.GetTree();
        tree.ProcessFrame += Update;
        layer.TreeExiting += () => tree.ProcessFrame -= Update;
        Update();

        Sprite2D Icon(string name)
        {
            var icon = new Sprite2D { Texture = GD.Load<Texture2D>(Images + "powers/" + name + "_power.png"), Visible = false };
            layer.AddChild(icon);
            return icon;
        }

        void Update()
        {
            bool active = combat.CurrentSide == CombatSide.Player && !CombatManager.Instance.IsOverOrEnding;
            bool ready = active && seats.Any(s => s.Player.Creature.IsAlive && s.Player.Creature.HasPower<ReadyPower>());
            var current = active ? PartyRelay.Current(combat) : null;
            var next = current == null ? null : PartyRelay.Next(combat, current);
            foreach (var (player, arrow, check) in seats)
            {
                arrow.Visible = check.Visible = false;
                if (!active || player.Creature.IsDead || player.Creature.GetCreatureNode() is not { } node) continue;
                var rect = node.Hitbox.GetGlobalRect().Abs();
                var point = new Vector2(rect.GetCenter().X, rect.Position.Y - 26);
                if (player == current || player == next)
                {
                    arrow.Visible = true;
                    arrow.Rotation = Mathf.Pi / 2;
                    arrow.Scale = Vector2.One * (player == current ? .74f : .48f);
                    arrow.Modulate = new Color(1, 1, 1, player == current ? 1 : .4f);
                    arrow.GlobalPosition = point;
                }
                check.Visible = ready && player.PlayerCombatState?.Energy == 0;
                check.Scale = Vector2.One * .56f;
                check.GlobalPosition = point + Vector2.Right * 42;
            }
        }
    }

    internal static void Confirmed(ICombatState combat)
    {
        if (Canvas?.GetNodeOrNull<Node2D>("PippiParty") is not { } layer) return;
        int turn = combat.RoundNumber;
        if (layer.HasMeta("readyTurn") && layer.GetMeta("readyTurn").AsInt32() == turn) return;
        layer.SetMeta("readyTurn", turn);
        Sound(layer, "match-start", -5);
    }

    internal static void Pass(Player from, Player to)
    {
        var players = to.RunState.Players;
        int color = 3;
        if (players.Count > ColorsBySeat.Length)
            for (int i = 0; i < players.Count; i++)
                if (players[i] == to) { color = i; break; }
        Hit(from.Creature, to.Creature, color);
    }

    internal static Color SeatColor(int seat) => seat < ColorsBySeat.Length ? ColorsBySeat[seat] :
        Color.FromHsv((.74f + (seat - ColorsBySeat.Length) * .618034f) % 1f, .66f, 1f);

    internal static void Hit(Creature from, Creature? to, int seat)
    {
        if (Canvas is not { } canvas || from.GetCreatureNode() is not { } source) return;
        var start = source.VfxSpawnPosition;
        var end = to?.GetCreatureNode()?.VfxSpawnPosition ?? start;
        var color = SeatColor(seat);
        var cursor = new Sprite2D { Texture = GD.Load<Texture2D>(Images + "monsters/main_menu/cursor.png"),
            Modulate = color, ZIndex = 4 };
        if (cursor.Texture == null) return;
        canvas.AddChild(cursor);
        float scale = 46f / cursor.Texture.GetWidth();
        cursor.Scale = Vector2.One * scale;
        cursor.GlobalPosition = start;
        var trail = new Line2D { Width = 4, DefaultColor = color, ZIndex = 3 };
        canvas.AddChild(trail);
        var tween = cursor.CreateTween();
        tween.TweenMethod(Callable.From<float>(t =>
        {
            Vector2 At(float u) => start.Lerp(end, u) + Vector2.Up * (104 * u * (1 - u));
            cursor.GlobalPosition = At(t);
            trail.Points = [trail.ToLocal(At(Math.Max(0, t - .2f))), trail.ToLocal(At(t))];
        }), 0f, 1f, .12).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.In);
        tween.TweenCallback(Callable.From(() => { trail.QueueFree(); Sound(canvas, "normal-hitnormal", -9); }));
        tween.TweenProperty(cursor, "scale", Vector2.One * scale * 1.5f, .15);
        tween.Parallel().TweenProperty(cursor, "modulate:a", 0f, .15);
        tween.TweenCallback(Callable.From(cursor.QueueFree));
    }
}
