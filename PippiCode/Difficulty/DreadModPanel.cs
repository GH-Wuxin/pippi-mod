using Godot;
using MegaCrit.Sts2.addons.mega_text;
using MegaCrit.Sts2.Core.Localization;

namespace Pippi.PippiCode.Difficulty;

/// <summary>Non-modal Dread lobby controls; authoritative selection stays in HardRockLobby.</summary>
internal sealed class DreadModPanel
{
    private const string Atlas = "res://images/atlases/ui_atlas.sprites/";
    private const string OpenArt = Atlas + "popup_confirm_button.tres";
    private const string TileArt = Atlas + "submenu_compendium_button.tres";
    private const string DreadPanelArt = "res://images/ui/fuzzy_nine_patch_char_select.png";
    private const string CloseArt = "res://images/atlases/compressed_atlas.sprites/back_button_x.tres";
    private const string BoldFont = "res://themes/kreon_bold_glyph_space_two.tres";
    private const string BodyFont = "res://themes/kreon_regular_glyph_space_one.tres";
    private const string LocalStableIcons = "user://pippi-stable-mod-icons/";
    private const int TileWidth = 150;
    private const int TileHeight = 198;
    private const int TileGap = 12;
    private const int Inset = 26;
    private const int PanelWidth = 6 * TileWidth + 5 * TileGap + 2 * Inset;
    private const int PanelHeight = 303;

    private static readonly Color Cream = new(1f, .965f, .886f);
    private static readonly Color Gold = new(.94f, .79f, .43f);
    private static readonly Color Muted = new(.79f, .76f, .83f);
    private static readonly Color DimIcon = new(.68f, .66f, .72f);
    private static readonly Color DimFrame = new(.42f, .39f, .47f);

    private readonly Button _opener;
    private readonly TextureRect _openerArt;
    private readonly MegaLabel _count;
    private readonly Control _panel;
    private readonly Control _surface;
    private readonly MegaLabel _hint;
    private readonly MegaLabel _summary;
    private readonly Button _close;
    private readonly Tile[] _tiles;
    private readonly IReadOnlyDictionary<string, Texture2D> _stableIcons;
    private Tween? _transition;
    private bool _expanded;
    private int _activeCount;

    public DreadModPanel(Control screen, Action<ChallengeMode> onSelect)
    {
        var bold = Load<Font>(BoldFont) ?? ThemeDB.FallbackFont;
        var body = Load<Font>(BodyFont) ?? ThemeDB.FallbackFont;
        var openerTexture = Load<Texture2D>(OpenArt);
        var closeTexture = Load<Texture2D>(CloseArt);
        _opener = new Button
        {
            Name = "PippiMod", Flat = openerTexture != null, AccessibilityName = "Mod",
            MouseDefaultCursorShape = Control.CursorShape.PointingHand,
        };
        screen.AddChild(_opener);
        TopRight(_opener, -270, 44, 126, 54);
        _openerArt = Texture(openerTexture, TextureRect.StretchModeEnum.KeepAspectCentered);
        _opener.AddChild(_openerArt);
        Fill(_openerArt, 0);
        var openerLabel = Label("Mod", bold, 27, 22, Cream);
        _opener.AddChild(openerLabel);
        Fill(openerLabel, 0);
        _count = Label("", bold, 17, 15, Gold);
        _opener.AddChild(_count);
        Place(_count, 93, 11, 24, 30);

        _panel = new Control
        {
            Name = "PippiModPanel", Visible = false,
            MouseFilter = Control.MouseFilterEnum.Stop,
        };
        screen.AddChild(_panel);
        TopRight(_panel, -144 - PanelWidth, 104, PanelWidth, PanelHeight);
        _surface = new Control
        {
            MouseFilter = Control.MouseFilterEnum.Ignore,
            PivotOffset = new Vector2(PanelWidth, 0),
        };
        _panel.AddChild(_surface);
        Place(_surface, 0, 0, PanelWidth, PanelHeight);
        var shell = new NinePatchRect
        {
            // Dread's ReadyAndWaitingPanel art forms the shared backdrop.
            Texture = Load<Texture2D>(DreadPanelArt),
            Modulate = new Color(.09f, .06f, .115f, .98f),
            PatchMarginLeft = 42, PatchMarginTop = 42,
            PatchMarginRight = 42, PatchMarginBottom = 42,
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        _surface.AddChild(shell);
        Fill(shell, 0);

        var title = Label(Local("title"), bold, 32, 25, Gold, HorizontalAlignment.Left);
        var divider = Rule(new Color(.72f, .53f, .30f, .53f));
        _surface.AddChild(title);
        _surface.AddChild(divider);
        Place(title, Inset, 16, 320, 38);
        Place(divider, Inset, 78, PanelWidth - 2 * Inset, 1);
        _hint = Label("", body, 18, 15, Muted, HorizontalAlignment.Left);
        _surface.AddChild(_hint);
        Place(_hint, Inset + 2, 50, 380, 24);
        _summary = Label("", bold, 20, 16, Cream, HorizontalAlignment.Right);
        _surface.AddChild(_summary);
        Place(_summary, 400, 23, PanelWidth - 461, 28);
        _close = new Button
        {
            Flat = closeTexture != null,
            Text = closeTexture == null ? "×" : "",
            TooltipText = Local("close"), AccessibilityName = Local("close"),
            MouseDefaultCursorShape = Control.CursorShape.PointingHand,
        };
        _surface.AddChild(_close);
        Place(_close, PanelWidth - 57, 18, 39, 39);
        var closeIcon = Texture(closeTexture, TextureRect.StretchModeEnum.KeepAspectCentered);
        _close.AddChild(closeIcon);
        Fill(closeIcon, 7);
        closeIcon.Modulate = Muted;
        _close.MouseEntered += () => closeIcon.Modulate = Colors.White;
        _close.MouseExited += () => closeIcon.Modulate = Muted;
        _close.Pressed += () => SetExpanded(false, animate: true, returnFocus: true);

        _stableIcons = ReadLocalStableIcons();
        var tileTexture = Load<Texture2D>(TileArt);
        var hrTexture = LoadHardRockIcon();
        _tiles =
        [
            new(_surface, 0, ChallengeMode.None, bold, body, tileTexture, hrTexture, new Color(1f, .64f, .73f), onSelect, IsInteractive),
            new(_surface, 1, ChallengeMode.Hidden, bold, body, tileTexture, null, new Color(1f, .80f, .48f), onSelect, IsInteractive),
            new(_surface, 2, ChallengeMode.DoubleTime, bold, body, tileTexture, null, new Color(.78f, .70f, 1f), onSelect, IsInteractive),
            new(_surface, 3, ChallengeMode.Flashlight, bold, body, tileTexture, null, new Color(.88f, .91f, 1f), onSelect, IsInteractive),
            new(_surface, 4, ChallengeMode.SuddenDeath, bold, body, tileTexture, null, new Color(1f, .73f, .53f), onSelect, IsInteractive),
            new(_surface, 5, ChallengeMode.Whitecar, bold, body, tileTexture, LoadWhitecarIcon(), Colors.White, onSelect, IsInteractive),
        ];
        for (int i = 0; i < _tiles.Length; i++)
        {
            var button = _tiles[i].Button;
            button.FocusNeighborLeft = button.GetPathTo(i == 0 ? _close : _tiles[i - 1].Button);
            button.FocusNeighborRight = button.GetPathTo(i == _tiles.Length - 1 ? _close : _tiles[i + 1].Button);
            button.FocusNeighborTop = button.GetPathTo(_opener);
        }
        _close.FocusNeighborBottom = _close.GetPathTo(_tiles[^1].Button);

        _opener.Pressed += () => SetExpanded(!_expanded, animate: true);
        _opener.MouseEntered += PaintOpener;
        _opener.MouseExited += PaintOpener;
        _opener.FocusEntered += PaintOpener;
        _opener.FocusExited += PaintOpener;
        screen.VisibilityChanged += () =>
        {
            if (!screen.IsVisibleInTree())
                Close();
        };
    }

    private bool IsInteractive() => _expanded && !_opener.Disabled;

    public void Close() => SetExpanded(false, animate: false);

    private void SetExpanded(bool open, bool animate, bool returnFocus = false)
    {
        if (open && _opener.Disabled)
            return;
        var wasVisible = _panel.Visible;
        _expanded = open;
        _transition?.Kill();
        _transition = null;
        _panel.MouseBehaviorRecursive = open ? Control.MouseBehaviorRecursiveEnum.Inherited : Control.MouseBehaviorRecursiveEnum.Disabled;
        _panel.FocusBehaviorRecursive = open ? Control.FocusBehaviorRecursiveEnum.Inherited : Control.FocusBehaviorRecursiveEnum.Disabled;
        _opener.FocusNeighborBottom = open ? _opener.GetPathTo(_close) : new NodePath();
        PaintOpener();

        if (!open)
        {
            foreach (var tile in _tiles)
                tile.FinishAnimation();
            if (returnFocus && !_opener.Disabled)
                _opener.GrabFocus();
            if (!animate || !wasVisible)
            {
                _panel.Hide();
                return;
            }
        }
        else if (!wasVisible)
        {
            _surface.Position = new Vector2(0, -14);
            _surface.Scale = Vector2.One * .978f;
            _surface.Modulate = new Color(1f, 1f, 1f, 0f);
            _panel.Show();
        }

        // The visual surface moves, not the fixed, top-right panel anchor.
        _transition = _panel.CreateTween().SetParallel().SetEase(Tween.EaseType.Out).SetTrans(Tween.TransitionType.Cubic);
        _transition.TweenProperty(_surface, "position:y", open ? 0f : -10f, open ? .25 : .15);
        _transition.TweenProperty(_surface, "scale", Vector2.One * (open ? 1f : .98f), open ? .25 : .15);
        _transition.TweenProperty(_surface, "modulate:a", open ? 1f : 0f, open ? .18 : .13);
        if (!open)
            _transition.Chain().TweenCallback(Callable.From(_panel.Hide));
    }

    private void PaintOpener()
    {
        var highlighted = _expanded || _opener.IsHovered() || _opener.HasFocus() || _activeCount > 0;
        _openerArt.Modulate = _opener.Disabled ? DimFrame : highlighted ? Colors.White : new Color(.83f, .81f, .88f);
    }

    public void Refresh(bool hr, ChallengeMode modes, bool canEdit, bool locked, bool animate)
    {
        _opener.Disabled = locked;
        _opener.MouseDefaultCursorShape = locked ? Control.CursorShape.Arrow : Control.CursorShape.PointingHand;
        var active = new List<string>();
        foreach (var tile in _tiles)
        {
            var (code, enabled) = tile.BaseMode switch
            {
                ChallengeMode.Whitecar => ("Whitecar", modes.HasFlag(ChallengeMode.Whitecar)),
                ChallengeMode.None => ("HR", hr),
                ChallengeMode.Hidden => ("HD", modes.HasFlag(ChallengeMode.Hidden)),
                ChallengeMode.DoubleTime when modes.HasFlag(ChallengeMode.Nightcore) => ("NC", true),
                ChallengeMode.DoubleTime => ("DT", modes.HasFlag(ChallengeMode.DoubleTime)),
                ChallengeMode.Flashlight => ("FL", modes.HasFlag(ChallengeMode.Flashlight)),
                ChallengeMode.SuddenDeath when modes.HasFlag(ChallengeMode.Perfect) => ("PF", true),
                _ => ("SD", modes.HasFlag(ChallengeMode.SuddenDeath)),
            };
            if (enabled)
                active.Add(code);
            tile.Paint(code, _stableIcons.GetValueOrDefault(code), enabled, canEdit, animate && _expanded, modes.HasFlag(ChallengeMode.Whitecar));
        }
        _activeCount = active.Count;
        var status = active.Count == 0 ? Local("none") : string.Join("  ·  ", active);
        _count.SetTextAutoSize(active.Count == 0 ? "" : active.Count.ToString());
        _summary.SetTextAutoSize(status);
        _summary.Modulate = active.Count == 0 ? Muted : Gold;
        _opener.TooltipText = status;
        _opener.AccessibilityDescription = status;
        _hint.SetTextAutoSize(Local(canEdit ? "choose" : "host"));
        PaintOpener();
        if (locked)
            Close();
    }

    private sealed class Tile
    {
        internal ChallengeMode BaseMode { get; }
        internal Button Button { get; }
        private readonly Control _face;
        private readonly TextureRect _art;
        private readonly TextureRect _icon;
        private readonly MegaLabel _badge;
        private readonly MegaLabel _description;
        private readonly MegaLabel _state;
        private readonly ColorRect _mark;
        private readonly Color _accent;
        private readonly Texture2D? _fixedIcon;
        private const float BaseY = 98f;
        private Tween? _animation;
        private bool _selected;
        private bool _hovered;
        private string _code = "";

        internal Tile(Control parent, int index, ChallengeMode mode, Font bold, Font body, Texture2D? frame,
            Texture2D? icon, Color accent, Action<ChallengeMode> select, Func<bool> isInteractive)
        {
            BaseMode = mode;
            _accent = accent;
            _fixedIcon = icon;
            Button = new Button { Flat = frame != null, MouseDefaultCursorShape = Control.CursorShape.PointingHand };
            parent.AddChild(Button);
            Place(Button, Inset + index * (TileWidth + TileGap), BaseY, TileWidth, TileHeight);
            _face = new Control
            {
                MouseFilter = Control.MouseFilterEnum.Ignore,
                PivotOffset = new Vector2(TileWidth / 2f, 65f)
            };
            Button.AddChild(_face);
            Place(_face, 0, 0, TileWidth, TileHeight);

            _art = Texture(frame, TextureRect.StretchModeEnum.KeepAspectCentered);
            _face.AddChild(_art);
            Place(_art, 0, 0, TileWidth, 104);

            _icon = Texture(icon, TextureRect.StretchModeEnum.KeepAspectCentered);
            _icon.Visible = icon != null;
            _face.AddChild(_icon);
            if (mode == ChallengeMode.Whitecar)
            {
                Place(_icon, 33, 0, 84, 76);
                var name = Label("Whitecar", bold, 18, 15, Colors.White);
                _face.AddChild(name);
                Place(name, 4, 73, TileWidth - 8, 23);
            }
            else Place(_icon, 33, 6, 84, 84);
            _badge = Label("", bold, 39, 34, Cream);
            _face.AddChild(_badge);
            Place(_badge, 8, 9, TileWidth - 16, 80);
            _mark = Rule(DimFrame);
            _face.AddChild(_mark);
            Place(_mark, 45, 100, 60, 2);
            _description = Label("", body, 18, 15, Cream);
            _description.AutowrapMode = TextServer.AutowrapMode.WordSmart;
            _face.AddChild(_description);
            Place(_description, 4, 107, TileWidth - 8, 68);
            _state = Label("", bold, 16, 13, Cream);
            _face.AddChild(_state);
            Place(_state, 5, 175, TileWidth - 10, 23);

            Button.Pressed += () =>
            {
                if (isInteractive())
                    select(mode);
            };
            Button.MouseEntered += RetargetHover;
            Button.MouseExited += RetargetHover;
            Button.FocusEntered += RetargetHover;
            Button.FocusExited += RetargetHover;
        }

        internal void Paint(string code, Texture2D? stableIcon, bool selected, bool canEdit, bool animate, bool whitecar)
        {
            var changed = _selected != selected || _code != code;
            var changedVariant = _selected && selected && _code != code;
            _selected = selected;
            _code = code;
            Button.Disabled = !canEdit;
            Button.FocusMode = canEdit ? Control.FocusModeEnum.All : Control.FocusModeEnum.None;
            Button.MouseDefaultCursorShape = canEdit ? Control.CursorShape.PointingHand : Control.CursorShape.Arrow;
            _icon.Texture = _fixedIcon ?? stableIcon;
            _icon.Visible = _icon.Texture != null;
            _badge.Visible = _icon.Texture == null;
            _badge.SetTextAutoSize(code);
            var description = Local((whitecar && code is ("HR" or "HD" or "DT" or "NC" or "FL") ? "whitecar." : "") + code + ".tip");
            _description.SetTextAutoSize(description);
            Button.AccessibilityName = code;
            Button.AccessibilityDescription = Button.TooltipText = description;
            var transition = canEdit && selected ? code switch
            {
                "DT" => "DT → NC", "SD" => "SD → PF",
                "NC" or "PF" => code + " → " + Local("off"),
                _ => null
            } : null;
            _state.SetTextAutoSize(transition ?? Local(selected ? "on" : "off"));
            _hovered = canEdit && (Button.IsHovered() || Button.HasFocus());
            if (!animate)
                FinishAnimation(_hovered);
            else if (changed)
                Animate(changedVariant ? 2 : selected ? 1 : 0);
        }

        private void RetargetHover()
        {
            var hovered = !Button.Disabled && (Button.IsHovered() || Button.HasFocus());
            if (hovered == _hovered || !Button.IsVisibleInTree())
                return;
            _hovered = hovered;
            Animate(0);
        }

        private float RestY => _selected ? (_hovered ? -10f : -8f) : _hovered ? -3f : 0f;
        private float RestScale => _selected ? 1.025f : 1f;
        private Color FrameColor => _selected ? _accent : _hovered ? DimFrame.Lerp(_accent, .42f) : DimFrame;
        private Color IconColor => BaseMode == ChallengeMode.Whitecar
            ? (_selected ? new Color(1.24f, 1.24f, 1.24f) : new Color(.51f, .51f, .54f))
            : _selected || _hovered ? Colors.White : DimIcon;
        private Color TextColor => _selected || _hovered ? Colors.White : Muted;
        private Color StatusColor => _selected ? _accent : Muted;

        private void Animate(int impulse)
        {
            // The stationary Button keeps an unchanged hit area while its face lifts.
            _animation?.Kill();
            _animation = _face.CreateTween().SetParallel().SetEase(Tween.EaseType.Out).SetTrans(Tween.TransitionType.Cubic);
            _animation.TweenProperty(_art, "modulate", FrameColor, .16);
            _animation.TweenProperty(_icon, "modulate", IconColor, .16);
            _animation.TweenProperty(_description, "modulate", TextColor, .16);
            _animation.TweenProperty(_state, "modulate", StatusColor, .16);
            _animation.TweenProperty(_mark, "color", FrameColor, .16);
            if (impulse > 0)
            {
                _animation.TweenProperty(_face, "position:y", RestY - (impulse == 2 ? 6f : 7f), .105);
                _animation.TweenProperty(_face, "scale", Vector2.One * (RestScale + .025f), .105);
                if (impulse == 2)
                    _icon.Modulate = new Color(.70f, .66f, .82f);
                _animation.Chain().TweenProperty(_face, "position:y", RestY, .18);
                _animation.Parallel().TweenProperty(_face, "scale", Vector2.One * RestScale, .18);
            }
            else
            {
                _animation.TweenProperty(_face, "position:y", RestY, .155);
                _animation.TweenProperty(_face, "scale", Vector2.One * RestScale, .155);
            }
        }

        internal void FinishAnimation(bool hovered = false)
        {
            _animation?.Kill();
            _animation = null;
            _hovered = hovered;
            _face.Position = new Vector2(0, RestY);
            _face.Scale = Vector2.One * RestScale;
            _art.Modulate = FrameColor;
            _icon.Modulate = IconColor;
            _description.Modulate = TextColor;
            _state.Modulate = StatusColor;
            _mark.Color = FrameColor;
        }
    }

    private static ColorRect Rule(Color color) => new()
    {
        Color = color, MouseFilter = Control.MouseFilterEnum.Ignore
    };

    internal static Texture2D? LoadWhitecarIcon() => WhitecarIcon.Value;
    private static readonly Lazy<Texture2D?> WhitecarIcon = new(() =>
    {
        // Self-contained vector art: the off/on tint is applied by the tile. No private skin required.
        const string svg = """
        <svg xmlns="http://www.w3.org/2000/svg" width="64" height="64" viewBox="0 0 64 64" role="img" aria-labelledby="title">
          <title id="title">Whitecar</title>
          <g stroke-linecap="round" stroke-linejoin="round">
            <!-- Two short, cool-grey speed marks behind the hatch. -->
            <path d="M2.8 30.5 6 31.8M4.6 24.7l5.7 2.4" fill="none" stroke="#9daec0" stroke-width="1.8"/>
        
            <!-- Tires share an axle direction; the far wheel only peeks below the bumper. -->
            <path d="M53.6 36.8c3.5.2 5.5 3.2 4.4 7.1-1 3.5-3.4 5.2-6.7 4.8l-1.5-3.6z" fill="#222d42" stroke="#111827" stroke-width="2"/>
            <path d="M8.1 36.4c1.1-4 4.4-5.1 7.5-3.4 3.3 1.9 4.2 6 2.7 9.5-1.4 3.3-4.4 4.6-7.4 3.2-3.2-1.5-4.1-5.5-2.8-9.3zm19 8.4c1.5-4.1 5-5.3 8.2-3.4 3.4 2 4.4 6 2.8 9.8-1.5 3.6-4.8 5.2-7.9 3.7-3.5-1.6-4.6-6.1-3.1-10.1z" fill="#222d42" stroke="#111827" stroke-width="2"/>
        
            <!-- Three-quarter front, with flared wheel arches and a steep, compact hatch roof. -->
            <path d="M7.4 25.8 13 23l5.5-6.2 11.7-4 11.6 4.5 7.9 10.3 7.6 5.7c2.6 1.9 3.8 4.7 3.5 7.5l-.4 3.2L42 51.7l-6-2.5c.5-3.4-.7-6.1-3.3-6.9-2.4-.8-4.8 1-5.7 4.5l-8.9-3.7c.4-3.3-.7-5.8-3-6.7-2.5-.9-4.8.7-5.8 3.6l-3.9-1.8-1.2-6.7z" fill="#fff" stroke="#111827" stroke-width="2.5"/>
            <path d="M6.1 31.7 34.4 43.5l6.6 2.8.5 4-4.3-1.8c.3-3.5-1-6.3-4.1-7.2-2.9-.8-5.4 1-6.7 4.1l-7.1-3c.2-3.3-1-5.9-3.8-6.9-2.7-1-5.1.4-6.7 3.1l-2.4-1.1z" fill="#c8d6e5"/>
            <path d="m38.4 38.9 17.4-6.8 2.1 1.7-17.7 7.4z" fill="#d8e2eb"/>
        
            <!-- Large windows set inside the white pillars. -->
            <path d="m13.2 25 6.2-6.3 9.5 3.7 4.8 9.7z" fill="#344763" stroke="#111827" stroke-width="1.45"/>
            <path d="m31.1 22.2 10.5-3.9 6.5 9-12.9 5.2z" fill="#3f5676" stroke="#111827" stroke-width="1.45"/>
            <path d="m34.1 23.1 6.9-2.5 1.3 1.8-7.5 2.9z" fill="#7792af"/>
            <path d="m14.8 25 4.8-4.8 3.4 1.4-3.7 5.1z" fill="#58708e"/>
            <path d="m23.5 21.1 2.9 8.1" fill="none" stroke="#111827" stroke-width="1.4"/>
        
            <!-- A small rally livery slash, echoing the red tow loop. -->
            <path d="m19.4 35.1 6.7 2.8-1.6 1.7-6.7-2.8z" fill="#e47270"/>
        
            <!-- Low rally hood vent, broad dark grille, and squared lamps. -->
            <path d="m37.5 35.5 8.6-3.4 2 1.4-8.6 3.5z" fill="#647990"/>
            <path d="m39 42.6 4 1.9 15.8-6.6-.3 4.9-16 6.8-3.9-1.8z" fill="#233146"/>
            <path d="m39.7 41 3.8 1.5 2.4-1-1.3 3.3-2.2.9-2.8-1.3zm14.2-3.2 4.5-1.9.6 1.7-.2 1.1-5.8 2.4z" fill="#ecfaff"/>
            <path d="m49.5 44.8 2.9-1.2" fill="none" stroke="#f07876" stroke-width="1.45"/>
            <path d="M12.1 40.5c.4-1.3 1.5-1.7 2.5-1.1 1 .6 1.4 1.9.9 3-.4 1.1-1.5 1.5-2.5 1s-1.3-1.8-.9-2.9zm19 7.8c.5-1.4 1.6-1.8 2.6-1.2s1.4 1.9.9 3.1c-.5 1.2-1.6 1.7-2.6 1.1s-1.4-1.9-.9-3z" fill="#aebdd0"/>
          </g>
        </svg>
        """;
        using var image = new Image();
        return image.LoadSvgFromString(svg, 1.5f) == Error.Ok ? ImageTexture.CreateFromImage(image) : null;
    });

    internal static Texture2D? LoadHardRockIcon() => Load<Texture2D>(MainFile.ResPath + "/images/ui/hard_rock.png");

    private static readonly Lazy<IReadOnlyDictionary<string, Texture2D>> LocalStableTextures = new(LoadLocalStableIcons);

    internal static IReadOnlyDictionary<string, Texture2D> ReadLocalStableIcons() => LocalStableTextures.Value;

    private static IReadOnlyDictionary<string, Texture2D> LoadLocalStableIcons()
    {
        // Optional private input, not packed and never downloaded by the mod.
        // Exact filename references: https://osu.ppy.sh/wiki/en/Skinning/Interface#mod-icons
        (string Code, string Suffix)[] names =
        [
            ("HD", "hidden"), ("DT", "doubletime"), ("NC", "nightcore"),
            ("FL", "flashlight"), ("SD", "suddendeath"), ("PF", "perfect"),
        ];
        var icons = new Dictionary<string, Texture2D>(StringComparer.Ordinal);
        foreach (var (code, suffix) in names)
        {
            var path = $"{LocalStableIcons}selection-mod-{suffix}.png";
            if (!Godot.FileAccess.FileExists(path))
                continue;
            using var file = Godot.FileAccess.Open(path, Godot.FileAccess.ModeFlags.Read);
            if (file == null || file.GetLength() is 0 or > 65536)
                continue;
            using var image = new Image();
            if (image.LoadPngFromBuffer(file.GetBuffer((long)file.GetLength())) == Error.Ok &&
                image.GetWidth() is > 0 and <= 256 && image.GetHeight() is > 0 and <= 256)
                icons.Add(code, ImageTexture.CreateFromImage(image));
        }
        return icons;
    }

    private static string Local(string key) => new LocString("gameplay_ui", $"PIPPI_CHALLENGE.{key}").GetFormattedText();

    private static T? Load<T>(string path) where T : Resource =>
        ResourceLoader.Exists(path) ? GD.Load<T>(path) : null;

    private static MegaLabel Label(string text, Font font, int max, int min, Color color,
        HorizontalAlignment align = HorizontalAlignment.Center)
    {
        // The game's MegaLabel applies its own locale font substitution, including Chinese.
        var label = new MegaLabel
        {
            Text = text, MaxFontSize = max, MinFontSize = min, HorizontalAlignment = align,
            VerticalAlignment = VerticalAlignment.Center, MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        label.AddThemeFontOverride("font", font);
        label.AddThemeColorOverride("font_color", color);
        return label;
    }

    private static TextureRect Texture(Texture2D? texture, TextureRect.StretchModeEnum mode) =>
        new()
        {
            Texture = texture, StretchMode = mode,
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };

    private static void TopRight(Control control, float x, float y, float width, float height)
    {
        control.AnchorLeft = control.AnchorRight = 1f;
        control.OffsetLeft = x; control.OffsetTop = y;
        control.OffsetRight = x + width; control.OffsetBottom = y + height;
    }

    private static void Place(Control control, float x, float y, float width, float height)
    {
        control.Position = new Vector2(x, y);
        control.Size = new Vector2(width, height);
    }

    private static void Fill(Control control, float inset)
    {
        control.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        control.OffsetLeft = control.OffsetTop = inset;
        control.OffsetRight = control.OffsetBottom = -inset;
    }
}
