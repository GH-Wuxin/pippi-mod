using Godot;
using MegaCrit.Sts2.Core.Localization;

namespace Pippi.PippiCode.Character;

// Local presentation, never a card action. The title strip itself is click-through;
// only the lock is interactive. No model, run or save data is written here.
internal sealed partial class BeatmapPlayerStrip : Control
{
    private const float Width = 284f;
    private const float TextWidth = Width - 64;
    private const float TextSpeed = 34f;
    private static readonly Color Pink = new("#ff8dba");
    private static readonly Color Paper = new("#fff4e6");
    private static readonly Color Dark = new("#211a2a");
    private static readonly Color Gold = new("#ffd287");
    private static readonly Color Muted = new("#bcb1c9");
    private readonly Button _button = new()
    {
        Name = "LockMusic", Position = new((Width - 152) / 2, 0), Size = new(152, 36),
        FocusMode = FocusModeEnum.None, MouseDefaultCursorShape = CursorShape.PointingHand,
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
        Size = new Vector2(Width, 82);
        _button.Pressed += toggle;
        _button.AddThemeFontSizeOverride("font_size", 19);
        _button.AddThemeStyleboxOverride("normal", Capsule(new Color("#2b2035f2"),new Color("#ab879c"),17));
        _button.AddThemeStyleboxOverride("hover", Capsule(new Color("#4b3047"),Pink,17));
        _button.AddThemeStyleboxOverride("pressed", Capsule(new Color("#643750"),Pink,17));
        _button.AddThemeColorOverride("font_color", Paper);
        _button.AddThemeColorOverride("font_hover_color", Colors.White);
        AddChild(_button);
        var viewport = new Control
        {
            Name = "TitleWindow", MouseFilter = MouseFilterEnum.Ignore, ClipContents = true,
            Position = new Vector2(45, 42), Size = new Vector2(TextWidth, 32)
        };
        AddChild(viewport);
        _title.AddThemeFontSizeOverride("font_size", 20);
        viewport.AddChild(_title);
    }

    public override void _Ready()
    {
        _chinese = LocManager.Instance.Language == "zhs";
        SetAnchorsPreset(LayoutPreset.CenterTop);
        OffsetLeft = -Width / 2;
        OffsetRight = Width / 2;
        OffsetTop = 108;
        OffsetBottom = 190;
    }

    private static StyleBoxFlat Capsule(Color fill, Color stroke, int radius)
    {
        var style = new StyleBoxFlat { BgColor = fill, BorderColor = stroke, CornerDetail = 10 };
        style.SetBorderWidthAll(1);
        style.SetCornerRadiusAll(radius);
        return style;
    }

    internal void ShowChart(string chartTitle, string audioTitle, bool audioMatchesChart, bool locked)
    {
        _locked = locked;
        _length = (float)(_player.Stream?.GetLength() ?? 0);
        _showAudioProgress = audioMatchesChart && _length > 0;
        _position = _player.GetPlaybackPosition();
        string title = chartTitle.Length > 0 ? chartTitle : (_chinese ? "尚未选择曲目" : "No chart selected");
        _button.Text = _chinese ? (locked ? "解除锁定" : "锁定音乐") : (locked ? "Unlock music" : "Lock music");
        _button.TooltipText = (_chinese ? "当前曲目：" : "Current chart: ") + title + "\n"
            + (_chinese ? "正在播放：" : "Audio playing: ") + audioTitle + "\n"
            + (_chinese ? "锁定只影响音乐播放，不影响切歌效果。"
                        : "Locking audio does not affect song-change effects.");
        _button.AddThemeColorOverride("font_color", locked ? Gold : Paper);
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
        _position = _player.GetPlaybackPosition();
        QueueRedraw();
    }

    public override void _Draw()
    {
        DrawStyleBox(_panel, new Rect2(0, 38, Width, 44));
        var accent = _locked ? Gold : Pink;
        var center = new Vector2(23,60);
        DrawCircle(center,14, Dark);
        DrawArc(center,13,0,Mathf.Tau,44,Muted,1,true);
        DrawArc(center,10,_position * 2, _position * 2 + 2.2f, 22, accent,1.8f,true);
        DrawCircle(center,5,accent);
        DrawCircle(center,1.6f,Dark);
        // Do not put the locked (or an ally's) audio progress under another chart.
        if (_showAudioProgress)
        {
            var start = new Vector2(45,73);
            DrawLine(start,start+new Vector2(TextWidth,0),new Color("#ffffff3d"),2);
            DrawLine(start,start+new Vector2(TextWidth * Mathf.Clamp(_position/_length,0,1),0),accent,2);
        }
    }
}
