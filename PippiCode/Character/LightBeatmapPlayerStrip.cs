using Godot;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Nodes.Multiplayer;

namespace Pippi.PippiCode.Character;

// Local presentation only. Only the disc and the lock receive input.
internal sealed partial class LightBeatmapPlayerStrip : Control
{
    private const float Width = 318f;
    private const float Height = 58f;
    private const float DockInset = 20f;
    private const float TitleLeft = 55f;
    private const float TextWidth = 184f;
    private const float TextSpeed = 34f;
    private const float ActionLeft = 242f;
    private const float ActionWidth = 69f;
    private const float ActionHeight = 48f;
    private static readonly Color Pink = new("#ff80b5");
    private static readonly Color Apricot = new("#ffc99f");
    private static readonly Color Paper = new("#fff4f7");
    private static readonly Color Quiet = new("#d6bed1");
    private static readonly Color Face = new("#22202cf5");
    private static readonly Color Rim = new("#92758a9b");
    private static readonly Color LockRim = new("#ab795aab");
    private static readonly Color Rail = new("#c98cb73d");
    private static readonly Color Shade = new("#241623");
    private static readonly Vector2 DiscCenter = new(28, 29);
    private static readonly Vector2[] ClosedShackle = [new(-3.7f, 0), new(-3.7f, -4.15f), new(-2.1f, -6.7f),
        new(2.1f, -6.7f), new(3.7f, -4.15f), new(3.7f, 0)];
    private static readonly Vector2[] OpenShackle = [new(-3.7f, 0), new(-3.7f, -4.75f), new(-2.1f, -7.25f),
        new(2.45f, -7.25f), new(4.65f, -5.05f), new(4.65f, -3.95f)];
    private static readonly Vector2[] Highlight = [new(30, 1.6f), new(58, 1.6f), new(144, 1.6f), new(225, 1.6f)];
    private static readonly Color[] Glint = [new("#f392bd00"), new("#f392bd4a"), new("#f392bd29"), new("#f392bd00")];

    private readonly Button _button = new()
    {
        Name = "LockMusic", Position = new(ActionLeft, 5), Size = new(ActionWidth, ActionHeight),
        // STS2's NCursorManager supplies custom Arrow and Help textures, not PointingHand.
        FocusMode = FocusModeEnum.All, MouseDefaultCursorShape = CursorShape.Arrow,
        MouseFilter = MouseFilterEnum.Stop, ShortcutFeedback = false
    };
    private readonly Label _title = MakeLabel("TrackTitle", 20);
    private readonly Label _caption = MakeLabel("ChartCaption", 12);
    private readonly Label _mode = MakeLabel("LockState", 12);
    private readonly Label _count = MakeLabel("SongChangeCount", 12);
    private readonly StyleBoxFlat _panel = Capsule(Face, Rim, 28);
    private readonly StyleBoxFlat _shadow = Capsule(new Color("#08061285"), Colors.Transparent, 29);
    private readonly StyleBoxFlat _lockBody = Capsule(Colors.Transparent, Quiet, 2);
    private AudioStreamPlayer _player = null!;
    private bool _locked;
    private bool _replay;
    private bool _canAct;
    private int _displayedChanges = -1;
    private Tween? _countTween;
    private bool _showAudioProgress;
    private float _length;
    private float _position;
    private float _overflow;
    private float _travel;
    private double _refresh;

    internal void Attach(AudioStreamPlayer player, Action toggle, Action browse)
    {
        _player = player;
        MouseFilter = MouseFilterEnum.Ignore;
        Size = new(Width, Height);

        var viewport = new Control
        {
            Name = "TitleWindow", MouseFilter = MouseFilterEnum.Ignore, ClipContents = true,
            Position = new(TitleLeft, 21), Size = new(TextWidth, 25)
        };
        AddChild(viewport);
        viewport.AddChild(_title);
        _title.AddThemeColorOverride("font_color", Paper);

        _caption.Position = new(TitleLeft, 6);
        _caption.Size = new(TextWidth, 15);
        _caption.AddThemeColorOverride("font_color", new Color("#edb3d0"));
        AddChild(_caption);

        _count.HorizontalAlignment = HorizontalAlignment.Right;
        _count.Position = new(TitleLeft + 97, 6);
        _count.Size = new(TextWidth - 97, 15);
        _count.AddThemeColorOverride("font_color", Quiet);
        AddChild(_count);

        _mode.Position = new(ActionLeft, 29);
        _mode.Size = new(ActionWidth, 17);
        _mode.HorizontalAlignment = HorizontalAlignment.Center;
        AddChild(_mode);

        // Retain normal pointer/controller/focus semantics, but never draw a
        // separate button box (including the default theme's focus and hover).
        var clear = new StyleBoxEmpty();
        foreach (string state in new[] { "normal", "hover", "pressed", "hover_pressed", "disabled", "focus" })
            _button.AddThemeStyleboxOverride(state, clear);
        _button.Pressed += toggle;
        _button.MouseEntered += UpdateActionVisual;
        _button.MouseExited += UpdateActionVisual;
        _button.FocusEntered += UpdateActionVisual;
        _button.FocusExited += UpdateActionVisual;
        _button.ButtonDown += UpdateActionVisual;
        _button.ButtonUp += UpdateActionVisual;
        AddChild(_button);
        var open = new Button { Name = "OpenLibrary", Position = new(4, 4), Size = new(48, 50),
            TooltipText = Local("library"), AccessibilityName = Local("library"), ShortcutFeedback = false };
        foreach (string state in new[] { "normal", "hover", "pressed", "hover_pressed", "disabled", "focus" })
            open.AddThemeStyleboxOverride(state, clear);
        open.Pressed += browse;
        AddChild(open);
    }

    public override void _Ready()
    {
        _caption.Text = Local("caption");
        ShowChanges(0, animate: false);
        SetAnchorsPreset(LayoutPreset.TopLeft, keepOffsets: true);
        UpdateDock();
    }

    private void UpdateDock()
    {
        // Stay below actual native relic and player rectangles, not guessed rows.
        float y = 158f;
        if (NRun.Instance?.GlobalUi is { } ui && GetParent() is CanvasItem room)
        {
            var canvasToRoom = room.GetGlobalTransformWithCanvas().AffineInverse();
            if (ui.RelicInventory is { } relics && IsInstanceValid(relics) && relics.GetParent() is CanvasItem parent)
            {
                var hudToRoom = canvasToRoom * parent.GetGlobalTransformWithCanvas();
                y = Mathf.Max(y, (hudToRoom * relics.GetBottomOfInventory()).Y + 12f);
            }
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
        Position = new(DockInset, y);
    }

    private static Label MakeLabel(string name, int size)
    {
        var label = new Label { Name = name, MouseFilter = MouseFilterEnum.Ignore, VerticalAlignment = VerticalAlignment.Center };
        label.AddThemeFontSizeOverride("font_size", size);
        return label;
    }

    private static StyleBoxFlat Capsule(Color fill, Color border, int radius)
    {
        var style = new StyleBoxFlat { BgColor = fill, BorderColor = border, CornerDetail = 14 };
        style.SetBorderWidthAll(1);
        style.SetCornerRadiusAll(radius);
        return style;
    }

    private Color Accent => _locked ? Apricot : Pink;
    private Color ActionColor => !_canAct ? new Color("#a192a5") : _button.IsPressed() ? Paper :
        _button.IsHovered() || _button.HasFocus() || _locked || _replay ? Accent : Quiet;

    private void UpdateActionVisual()
    {
        _mode.AddThemeColorOverride("font_color", ActionColor);
        QueueRedraw();
    }

    private static LocString Text(string key) => new("gameplay_ui", $"PIPPI_PLAYER.{key}");
    private static string Local(string key) => Text(key).GetFormattedText();
    private static string TrackLine(string key, string track)
    {
        var text = Text(key);
        text.Add("Track", track);
        return text.GetFormattedText();
    }

    internal void ShowChanges(int count, bool animate = true)
    {
        if (count == _displayedChanges) return;
        int previous = _displayedChanges;
        _displayedChanges = count;
        var text = Text("count");
        text.Add("Count", count);
        _count.Text = text.GetFormattedText();
        if (!animate || previous < 0 || count <= previous) return;

        _countTween?.Kill();
        _count.PivotOffset = _count.Size * new Vector2(0.98f, 0.55f);
        _count.Scale = new Vector2(1.19f, 1.19f);
        _count.Modulate = Accent;
        _countTween = CreateTween().SetParallel();
        _countTween.TweenProperty(_count, "scale", Vector2.One, 0.29f).SetTrans(Tween.TransitionType.Cubic)
            .SetEase(Tween.EaseType.Out);
        _countTween.TweenProperty(_count, "modulate", Colors.White, 0.44f);
    }

    internal void ShowChart(string chartTitle, string audioTitle, string? allyName, bool titleMatchesAudio,
        bool locked, bool canAct, bool battle)
    {
        _count.Visible = battle;
        _caption.Text = Local(battle ? "caption" : "library");
        _locked = locked;
        _canAct = canAct;
        _replay = canAct && !_player.Playing && !locked;
        _length = (float)(_player.Stream?.GetLength() ?? 0);
        _showAudioProgress = titleMatchesAudio && _length > 0 && _player.Playing;
        _position = _player.GetPlaybackPosition();
        string title = chartTitle;
        if (title.Length == 0)
        {
            if (allyName != null && audioTitle.Length > 0)
            {
                var remote = Text("teammate_track");
                remote.Add("Player", allyName.Length == 0 ? Local("teammate") : allyName);
                remote.Add("Track", audioTitle);
                title = remote.GetFormattedText();
            }
            else title = audioTitle.Length > 0 ? audioTitle : Local(battle ? "no_chart" : "browse");
        }

        string action = Local(!_canAct ? "no_audio" : _replay ? "replay" : locked ? "unlock" : "lock");
        string info = TrackLine("chart", title) + "\n"
            + (canAct ? TrackLine(_player.Playing ? "playing" : "ended", audioTitle) : Local("no_audio"))
            + "\n" + Local("info");
        _button.Disabled = !_canAct;
        _button.MouseFilter = _canAct ? MouseFilterEnum.Stop : MouseFilterEnum.Ignore;
        _button.AccessibilityName = action;
        _button.AccessibilityDescription = info;
        _button.TooltipText = action + "\n" + info;
        _mode.Text = Local(!_canAct ? "waiting" : _replay ? "replay" : locked ? "locked" : "follow");
        _panel.BorderColor = locked ? LockRim : Rim;
        UpdateActionVisual();
        if (_title.Text == title) return;
        _title.Text = title;
        _title.Size = new(_title.GetCombinedMinimumSize().X, 25);
        _overflow = Mathf.Max(0, _title.Size.X - TextWidth);
        _title.Position = Vector2.Zero;
        _travel = 0;
    }

    public override void _Process(double delta)
    {
        if (!IsInstanceValid(_player) || !Visible) return;
        if (_overflow > 0)
        {
            // Pause at both ends for a readable music-app marquee.
            const float rest = 1.3f * TextSpeed;
            _travel = (_travel + (float)delta * TextSpeed) % (2f * (_overflow + rest));
            float offset = Mathf.Clamp(Mathf.Min(_travel - rest, 2f * (_overflow + rest) - _travel), 0, _overflow);
            _title.Position = new(-offset, 0);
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
        DrawStyleBox(_shadow, new Rect2(-1, 2, Width + 2, Height + 1));
        DrawStyleBox(_panel, new Rect2(0, 0, Width, Height));
        DrawPolylineColors(Highlight, Glint, 1f, true);
        DrawHitCircle();
        DrawAction();

        // Only draw progress for the title it belongs to, not a locked or allied soundtrack.
        if (!_showAudioProgress) return;
        var start = new Vector2(TitleLeft, 48.5f);
        DrawLine(start, start + new Vector2(TextWidth, 0), Rail, 1.3f, true);
        var end = start + new Vector2(TextWidth * Mathf.Clamp(_position / _length, 0, 1), 0);
        DrawLine(start, end, Accent, 1.55f, true);
        DrawCircle(end, 2f, Accent, antialiased: true);
    }

    private void DrawHitCircle()
    {
        // osu! hit circle and approach ring; a visual cue, not a play/pause control.
        DrawCircle(DiscCenter, 19f, new Color("#14111bea"), antialiased: true);
        DrawArc(DiscCenter, 19f, 0, Mathf.Tau, 48, Pink with { A = 0.48f }, 1.1f, true);
        DrawCircle(DiscCenter, 12.5f, new Color("#51324a"), antialiased: true);
        DrawArc(DiscCenter, 12.5f, 0, Mathf.Tau, 44, Pink, 1.75f, true);
        DrawArc(DiscCenter, 16.0f, -2.34f, -0.8f, 18, Paper with { A = 0.45f }, 0.9f, true);
        DrawString(ThemeDB.FallbackFont, DiscCenter + new Vector2(-12.5f, 5.0f), "1",
            HorizontalAlignment.Center, 25f, 15, Paper);
    }

    private void DrawAction()
    {
        // Nothing at the trailing edge looks or behaves like a second panel.
        // Focus is a small accent underline instead of a nested rectangle.
        var center = new Vector2(ActionLeft + ActionWidth / 2f, 22);
        var color = ActionColor;
        _lockBody.BorderColor = color;
        DrawSetTransform(center);
        if (_replay)
        {
            DrawArc(new Vector2(0, 0.7f), 5.9f, -0.1f, 5.43f, 32, color, 1.5f, true);
            DrawPolyline([new(5.52f, -5.93f), new(5.18f, -3.45f), new(2.54f, -3.43f)], color, 1.6f, true);
        }
        else
        {
            DrawPolyline(_locked ? ClosedShackle : OpenShackle, color, 1.55f, true);
            DrawStyleBox(_lockBody, new Rect2(-5.8f, -0.15f, 11.6f, 8f));
            DrawCircle(new Vector2(0, 3.5f), 1.15f, color, antialiased: true);
        }
        if (_button.HasFocus() && !_button.IsHovered())
            DrawLine(new Vector2(-11, 25.5f), new Vector2(11, 25.5f), Accent, 1.5f, true);
        DrawSetTransform(Vector2.Zero);
    }
}
