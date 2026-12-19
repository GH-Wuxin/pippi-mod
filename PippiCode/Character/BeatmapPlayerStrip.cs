using Godot;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Nodes.Multiplayer;

namespace Pippi.PippiCode.Character;

// Local presentation, never a card action. The title strip itself is click-through;
// only the lock is interactive. No model, run or save data is written here.
internal sealed partial class BeatmapPlayerStrip : Control
{
    private const float Width = 284f;
    private const float DockInset = 20f;
    private const float LockHitSize = 44f;
    private const float PlayerTop = LockHitSize + 4f;
    private const float PlayerHeight = 44f;
    private const float TextWidth = Width - 64;
    private const float TextSpeed = 34f;
    private static readonly Color Pink = new("#ff8dba");
    private static readonly Color Paper = new("#fff4e6");
    private static readonly Color Dark = new("#211a2a");
    private static readonly Color Gold = new("#ffd287");
    private static readonly Color Muted = new("#bcb1c9");
    private readonly LockButton _button = new()
    {
        Name = "LockMusic", Position = new(1, 0), Size = new(LockHitSize, LockHitSize),
        FocusMode = FocusModeEnum.All, MouseDefaultCursorShape = CursorShape.PointingHand,
        MouseFilter = MouseFilterEnum.Stop, ShortcutFeedback = false
    };
    private readonly Label _title = new()
    {
        Name = "TrackTitle", MouseFilter = MouseFilterEnum.Ignore,
        VerticalAlignment = VerticalAlignment.Center
    };
    private readonly StyleBoxFlat _panel = Capsule(new Color("#1f1828e5"), new Color("#866b8099"), 20);
    private AudioStreamPlayer _player = null!;
    private bool _locked;
    private bool _showAudioProgress;
    private float _length;
    private float _position;
    private float _overflow;
    private float _travel;
    private double _refresh;
    private bool _chinese;

    internal void Attach(AudioStreamPlayer player, Action toggle)
    {
        _player = player;
        MouseFilter = MouseFilterEnum.Ignore;
        Size = new Vector2(Width, PlayerTop + PlayerHeight);
        _button.Pressed += toggle;
        var clear = new StyleBoxEmpty();
        foreach (string state in new[] { "normal", "hover", "pressed", "hover_pressed", "disabled", "focus" })
            _button.AddThemeStyleboxOverride(state, clear);
        AddChild(_button);
        var viewport = new Control
        {
            Name = "TitleWindow", MouseFilter = MouseFilterEnum.Ignore, ClipContents = true,
            Position = new Vector2(45, PlayerTop + 4), Size = new Vector2(TextWidth, 32)
        };
        AddChild(viewport);
        _title.AddThemeFontSizeOverride("font_size", 20);
        viewport.AddChild(_title);
    }

    public override void _Ready()
    {
        _chinese = LocManager.Instance.Language == "zhs";
        SetAnchorsPreset(LayoutPreset.TopLeft, keepOffsets: true);
        UpdateDock();
    }

    private void UpdateDock()
    {
        // Keep the whole player below the native relic rows, including after
        // an acquisition or resize. Inventory is positioned in the global HUD.
        float y = 158f;
        if (NRun.Instance?.GlobalUi is { } ui && GetParent() is CanvasItem room)
        {
            var canvasToRoom = room.GetGlobalTransformWithCanvas().AffineInverse();
            if (ui.RelicInventory is { } relics && IsInstanceValid(relics) && relics.GetParent() is CanvasItem parent)
            {
                var hudToRoom = canvasToRoom * parent.GetGlobalTransformWithCanvas();
                y = Mathf.Max(y, (hudToRoom * relics.GetBottomOfInventory()).Y + 12f);
            }
            // Party panes are immediately beneath the relics, at the same
            // left edge. Follow their actual input rectangles too.
            if (ui.MultiplayerPlayerContainer is { } party && IsInstanceValid(party) && party.IsVisibleInTree())
                foreach (var seat in party.GetChildren().OfType<NMultiplayerPlayerState>())
                {
                    if (seat.Hitbox is not { } hitbox || !hitbox.IsVisibleInTree()) continue;
                    var hitToRoom = canvasToRoom * hitbox.GetGlobalTransformWithCanvas();
                    var start = hitToRoom * Vector2.Zero;
                    var end = hitToRoom * hitbox.Size;
                    if (end.X > DockInset && start.X < DockInset + Width)
                        y = Mathf.Max(y, end.Y + 12f);
                }
        }
        Position = new Vector2(DockInset, y);
    }

    private static StyleBoxFlat Capsule(Color fill, Color stroke, int radius)
    {
        var style = new StyleBoxFlat { BgColor = fill, BorderColor = stroke, CornerDetail = 10 };
        style.SetBorderWidthAll(1);
        style.SetCornerRadiusAll(radius);
        return style;
    }

    private sealed partial class LockButton : Button
    {
        private const float BadgeRadius = 14.5f;
        private static readonly Color RestingFill = new("#261f2ef2");
        private static readonly Color HoveredFill = new("#402d45");
        private static readonly Color PressedFill = new("#53334e");
        private static readonly Color RestingStroke = new("#968094bd");
        private static readonly Vector2[] ClosedShackle =
            [new(-4, 0), new(-4, -4.5f), new(-3.2f, -6.5f), new(-1.7f, -7.5f), new(1.7f, -7.5f), new(3.2f, -6.5f), new(4, -4.5f), new(4, 0)];
        private static readonly Vector2[] OpenShackle =
            [new(-4, 0), new(-4, -5.1f), new(-3.1f, -7.3f), new(-1.3f, -8.6f), new(2, -8.6f), new(3.9f, -7.3f), new(4.9f, -5.1f), new(4.9f, -4.1f)];
        private readonly StyleBoxFlat _case = new() { CornerDetail = 6 };
        private bool _locked;

        public override void _Ready()
        {
            _case.SetCornerRadiusAll(2);
            MouseEntered += QueueRedraw;
            MouseExited += QueueRedraw;
            FocusEntered += QueueRedraw;
            FocusExited += QueueRedraw;
            ButtonDown += QueueRedraw;
            ButtonUp += QueueRedraw;
        }

        internal void SetLock(bool locked, string action, string info)
        {
            _locked = locked;
            AccessibilityName = action;
            AccessibilityDescription = info;
            TooltipText = action + "\n" + info;
            QueueRedraw();
        }

        public override void _Draw()
        {
            // The small badge leaves a full 44px target, without stealing input from the song title.
            DrawSetTransform(Size * 0.5f);
            bool hover = IsHovered();
            var fill = IsPressed() ? PressedFill : hover ? HoveredFill : RestingFill;
            var rim = _locked ? Gold : hover ? Pink : RestingStroke;
            var glyph = _locked ? Gold : Paper;
            DrawCircle(Vector2.Zero, BadgeRadius, fill, antialiased: true);
            DrawArc(Vector2.Zero, BadgeRadius, 0, Mathf.Tau, 48, rim, 1.1f, true);
            if (HasFocus() && !hover)
                DrawArc(Vector2.Zero, BadgeRadius + 3f, 0, Mathf.Tau, 48, Paper, 1.1f, true);

            DrawPolyline(_locked ? ClosedShackle : OpenShackle, glyph, 1.85f, true);
            _case.BgColor = glyph;
            DrawStyleBox(_case, new Rect2(-6.5f, -0.75f, 13f, 9.5f));
            DrawCircle(new Vector2(0, 2.7f), 1.35f, fill, antialiased: true);
            DrawLine(new Vector2(0, 3.8f), new Vector2(0, 5.5f), fill, 1.25f, true);
        }
    }

    internal void ShowChart(string chartTitle, string audioTitle, bool audioMatchesChart, bool locked)
    {
        _locked = locked;
        _length = (float)(_player.Stream?.GetLength() ?? 0);
        _showAudioProgress = audioMatchesChart && _length > 0;
        _position = _player.GetPlaybackPosition();
        string title = chartTitle.Length > 0 ? chartTitle : (_chinese ? "尚未选择曲目" : "No chart selected");
        string action = _chinese ? (locked ? "解除音乐锁定" : "锁定音乐") : (locked ? "Unlock music" : "Lock music");
        string info = (_chinese ? "当前曲目：" : "Current chart: ") + title + "\n"
            + (_chinese ? "正在播放：" : "Audio playing: ") + audioTitle + "\n"
            + (_chinese ? "锁定只影响音乐播放，不影响切歌效果。"
                        : "Locking audio does not affect song-change effects.");
        _button.SetLock(locked, action, info);
        _title.AddThemeColorOverride("font_color", locked ? Gold : Paper);
        _panel.BorderColor = locked ? Gold : new Color("#866b8099");
        if (_title.Text != title)
        {
            _title.Text = title;
            _title.Size = new Vector2(_title.GetCombinedMinimumSize().X, 32);
            _overflow = Mathf.Max(0, _title.Size.X - TextWidth);
            _title.Position = Vector2.Zero;
            _travel = 0;
        }
        QueueRedraw();
    }

    public override void _Process(double delta)
    {
        if (!IsInstanceValid(_player) || !Visible) return;
        if (_overflow > 0)
        {
            // Pause at both ends so the first and last words stay legible.
            const float rest = 1.3f * TextSpeed;
            _travel = (_travel + (float)delta * TextSpeed) % (2f * (_overflow + rest));
            float offset = Mathf.Clamp(Mathf.Min(_travel - rest, 2f * (_overflow + rest) - _travel), 0, _overflow);
            _title.Position = new Vector2(-offset, 0);
        }
        _refresh += delta;
        if (_refresh < 1.0 / 24) return;
        _refresh = 0;
        UpdateDock();
        _position = _player.GetPlaybackPosition();
        QueueRedraw();
    }

    public override void _Draw()
    {
        DrawStyleBox(_panel, new Rect2(0, PlayerTop, Width, PlayerHeight));
        var accent = _locked ? Gold : Pink;
        var center = new Vector2(23,PlayerTop + 22);
        DrawCircle(center,14, Dark);
        DrawArc(center,13,0,Mathf.Tau,44,Muted,1,true);
        DrawArc(center,10,_position * 2, _position * 2 + 2.2f, 22, accent,1.8f,true);
        DrawCircle(center,5,accent);
        DrawCircle(center,1.6f,Dark);
        // Do not put the locked (or an ally's) audio progress under another chart.
        if (_showAudioProgress)
        {
            var start = new Vector2(45,PlayerTop + 35);
            DrawLine(start,start+new Vector2(TextWidth,0),new Color("#ffffff3d"),2);
            DrawLine(start,start+new Vector2(TextWidth * Mathf.Clamp(_position/_length,0,1),0),accent,2);
        }
    }
}
