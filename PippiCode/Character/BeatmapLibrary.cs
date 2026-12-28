using System.Text.Json;
using Godot;
using MegaCrit.Sts2.Core.Localization;
using Pippi.PippiCode.Cards;
using Pippi.PippiCode.Settings;

namespace Pippi.PippiCode.Character;

// This drawer only sees the local deck and audio node. It never opens a chart,
// consumes a run RNG value or sends player choices to the other seats.
internal sealed partial class BeatmapLibrary : Panel
{
    private sealed record Info(string artist, int length, int preview);
    private static readonly Lazy<Dictionary<string,Info>> Index = new(() =>
        JsonSerializer.Deserialize<Dictionary<string,Info>>(Godot.FileAccess.GetFileAsString(
            MainFile.ResPath + "/audio/tracks.json")) ?? new());
    private static Info? Find(string? path) => path == null ? null :
        Index.Value.GetValueOrDefault(System.IO.Path.GetFileNameWithoutExtension(path));
    internal static bool HasTrack(string path) => Find(path) != null;
    internal static float Preview(string path) => (Find(path)?.preview ?? 0) / 1000f;
    private static string L(string key) => new LocString("gameplay_ui", "PIPPI_PLAYER." + key).GetFormattedText();
    private static string Clock(float seconds) => $"{(int)seconds / 60}:{(int)seconds % 60:00}";
    private static readonly Color Pink = new("#ff92c1"), Muted = new("#cfbdd3");
    private BeatmapCue _cue = null!;
    private Control _dock = null!;
    private readonly List<(string Path,Button Row)> _rows = [];
    private readonly VBoxContainer _list = new() { SizeFlagsHorizontal = SizeFlags.ExpandFill };
    private readonly HSlider _seek = new() { Name="Seek", Step=.1 };
    private readonly HSlider _volume = new() { Name="Volume", MaxValue=100, Step=1 };
    private Label _title = null!, _artist = null!, _elapsed = null!, _duration = null!, _level = null!;
    private Button _play = null!, _source = null!, _pin = null!;
    private bool _drag;
    private double _refresh;
    private int _deckSize;

    private static StyleBoxFlat Box(string color, int radius = 10)
    {
        var style = new StyleBoxFlat { BgColor = new Color(color), CornerDetail = 9 };
        style.SetCornerRadiusAll(radius);
        return style;
    }

    private static T At<T>(Control parent, T node, float x, float y, float w, float h) where T:Control
    {
        node.Position = new(x,y);
        node.Size = new(w,h);
        parent.AddChild(node);
        return node;
    }

    private static Label Line(Control parent, string value, int size, Color color, int x, int y, int w, int h)
    {
        var label = new Label { Text = value, VerticalAlignment = VerticalAlignment.Center,
            MouseFilter = MouseFilterEnum.Ignore, ClipText = true,
            TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis };
        label.AddThemeColorOverride("font_color",color);
        label.AddThemeFontSizeOverride("font_size",size);
        return At(parent,label,x,y,w,h);
    }

    private static Button KeyButton(string name, string text, Action click)
    {
        var b = new Button { Name=name, Text=text, ShortcutFeedback=false, ClipText=true };
        b.AddThemeStyleboxOverride("normal",Box("#353043"));
        b.AddThemeStyleboxOverride("hover",Box("#58405a"));
        b.AddThemeStyleboxOverride("pressed",Box("#71425d"));
        b.AddThemeFontSizeOverride("font_size",16);
        b.AddThemeColorOverride("font_color",new Color("#fff4fc"));
        b.Pressed += click;
        return b;
    }

    private static void SliderTheme(HSlider slider)
    {
        var bar = Box("#5b5068",3);
        bar.ContentMarginTop = bar.ContentMarginBottom = 2;
        slider.AddThemeStyleboxOverride("slider",bar);
        slider.AddThemeStyleboxOverride("grabber_area",Box("#ff8aba",3));
        slider.AddThemeStyleboxOverride("grabber_area_highlight",Box("#ffb4d0",3));
    }

    public override void _Ready()
    {
        Size = new(422,506);
        MouseFilter = MouseFilterEnum.Stop;
        var style = Box("#211d2bfc",20);
        style.ShadowColor = new Color("#09061680");
        style.ShadowSize = 10;
        style.BorderColor = new Color("#8d667e");
        style.SetBorderWidthAll(1);
        AddThemeStyleboxOverride("panel",style);
        Line(this,L("library"),15,Pink,22,12,280,24);
        At(this,KeyButton("Close","×",Hide),368,12,34,32);
        _title = Line(this,"",23,Colors.White,22,39,340,34);
        _artist = Line(this,"",15,Muted,22,74,374,22);
        _elapsed = Line(this,"",14,Muted,22,102,48,24);
        _duration = Line(this,"",14,Muted,357,102,55,24);
        SliderTheme(_seek);
        At(this,_seek,69,103,277,24);
        _seek.DragStarted += () => _drag = true;
        _seek.DragEnded += _ => _drag = false;
        _seek.ValueChanged += value =>
        {
            if (_cue.Stream == null) return;
            _cue.Seek((float)value);
            _elapsed.Text = Clock((float)value);
        };
        At(this,KeyButton("Previous",L("prev"),()=>Step(-1)),22,138,83,36);
        _play = At(this,KeyButton("Play","",()=>_cue.PauseOrPlay()),112,138,88,36);
        _play.AddThemeStyleboxOverride("normal",Box("#9a3769"));
        At(this,KeyButton("Next",L("next"),()=>Step(1)),207,138,83,36);
        _pin = At(this,KeyButton("Pin","",()=>_cue.PlayerAction()),297,138,103,36);
        _source = At(this,KeyButton("Source","",PippiAudioSettings.NextListeningMode),22,185,175,32);
        Line(this,L("volume"),14,Muted,211,188,55,26);
        SliderTheme(_volume);
        At(this,_volume,266,190,86,24);
        _volume.ValueChanged += PippiAudioSettings.AdjustVolume;
        _level = Line(this,"",14,Muted,360,187,52,29);
        Line(this,L("deck"),15,Pink,22,231,380,24);
        var scroll = new ScrollContainer { Name="Tracks", HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled,
            FollowFocus=true };
        At(this,scroll,17,263,388,224);
        scroll.AddChild(_list);
        _list.AddThemeConstantOverride("separation",5);
    }

    internal void Toggle(BeatmapCue cue, Control dock)
    {
        if (Visible) { Hide(); return; }
        _cue = cue;
        _dock = dock;
        Rebuild();
        Show();
        UpdateControls();
    }

    private void Rebuild()
    {
        foreach (Node row in _list.GetChildren()) { _list.RemoveChild(row); row.QueueFree(); }
        _rows.Clear();
        _deckSize = _cue.DeckSize;
        foreach (var card in _cue.Songs)
        {
            var path = BeatmapCue.SongPath(card);
            var info = Find(path)!;
            var row = KeyButton("Song" + _rows.Count, "", () => _cue.SelectSong(card));
            row.CustomMinimumSize = new(0,52);
            row.TooltipText = card.CanonicalInstance.Title + " · " + info.artist;
            row.AccessibilityName = row.TooltipText;
            _list.AddChild(row);
            var portrait = new TextureRect { Texture=GD.Load<Texture2D>(card.PortraitPath),
                MouseFilter=MouseFilterEnum.Ignore, ExpandMode=TextureRect.ExpandModeEnum.IgnoreSize,
                StretchMode=TextureRect.StretchModeEnum.KeepAspectCovered };
            At(row,portrait,7,5,56,42);
            Line(row,card.CanonicalInstance.Title,16,Colors.White,74,2,229,26);
            Line(row,info.artist,13,Muted,74,26,230,21);
            Line(row,Clock(info.length/1000f),14,Muted,311,10,55,32);
            _rows.Add((path,row));
        }
        if (_rows.Count == 0)
        {
            var empty = Line(_list,L("empty"),17,Muted,0,0,370,70);
            empty.CustomMinimumSize = new(0,70);
            empty.HorizontalAlignment = HorizontalAlignment.Center;
        }
    }

    private void Step(int delta)
    {
        var deck = _cue.Songs.ToArray();
        if (deck.Length == 0) return;
        int i = Array.FindIndex(deck,c => BeatmapCue.SongPath(c) == _cue.Track);
        if (i < 0 && delta < 0) i = 0;
        _cue.SelectSong(deck[(i + delta + deck.Length) % deck.Length]);
    }

    internal void UpdateControls()
    {
        var size = GetParent<Control>().Size;
        Position = new(_dock.Position.X, Mathf.Clamp(_dock.Position.Y+66f, 10f, Mathf.Max(10f,size.Y-Size.Y-18f)));
        if (_deckSize != _cue.DeckSize) Rebuild();
        var info = Find(_cue.Track);
        _title.Text = info == null ? L("no_chart") : _cue.TrackTitle;
        _artist.Text = info?.artist ?? L("browse");
        _level.Text = PippiAudioSettings.BeatmapVolume + "%";
        _volume.SetValueNoSignal(PippiAudioSettings.BeatmapVolume);
        _source.Text = L(PippiAudioSettings.BeatmapListening.ToString());
        float length = (float)(_cue.Stream?.GetLength() ?? 0);
        _duration.Text = Clock(length);
        _seek.Editable = length > 0 && _cue.Playing;
        if (!_drag)
        {
            float pos = _cue.Playing ? _cue.GetPlaybackPosition() : length;
            // Reset before reducing the range. Godot can emit ValueChanged on
            // a clamp when switching from a long song to a shorter one.
            _seek.SetValueNoSignal(0);
            _seek.MaxValue = Math.Max(.1f,length);
            _seek.SetValueNoSignal(pos);
            _elapsed.Text = Clock(pos);
        }
        _play.Text = L(_cue.Playing && !_cue.StreamPaused ? "pause" : "play");
        _play.Disabled = info == null && _rows.Count == 0;
        _pin.Disabled = info == null || !_cue.Playing;
        _pin.Text = L(_cue.Locked ? "unpin" : "pin");
        foreach (var (path,row) in _rows)
            row.SelfModulate = path == _cue.Track ? new Color(1.8f,1.21f,1.5f) : Colors.White;
    }

    public override void _Input(InputEvent input)
    {
        if (!Visible) return;
        if (input is InputEventKey { Pressed:true, Keycode:Key.Escape })
        {
            Hide();
            GetViewport().SetInputAsHandled();
        }
        else if (input is InputEventMouseButton { Pressed:true, ButtonIndex:MouseButton.Left } &&
                 !GetRect().HasPoint(GetParent<Control>().GetLocalMousePosition()) &&
                 !_dock.GetRect().HasPoint(GetParent<Control>().GetLocalMousePosition())) Hide();
    }

    public override void _Process(double delta)
    {
        if (!Visible || (_refresh += delta) < .12) return;
        _refresh = 0;
        UpdateControls();
    }
}
