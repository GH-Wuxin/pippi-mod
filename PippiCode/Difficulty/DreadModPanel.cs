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

        _stableIcons = ReadStableIcons();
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
            var tileEditable = canEdit && PippiChallengeModes.Available(tile.BaseMode) == tile.BaseMode;
            tile.Paint(code, _stableIcons.GetValueOrDefault(code), enabled, tileEditable, animate && _expanded, modes.HasFlag(ChallengeMode.Whitecar));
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

    internal static Texture2D? LoadWhitecarIcon() => Load<Texture2D>(MainFile.ResPath + "/images/ui/challenge/whitecar.png");
    internal static Texture2D? LoadHardRockIcon() => Load<Texture2D>(MainFile.ResPath + "/images/ui/hard_rock.png");

    private static string StableFilename(string code) => "selection-mod-" + (code switch
    {
        "HD" => "hidden", "DT" => "doubletime", "NC" => "nightcore", "FL" => "flashlight",
        "SD" => "suddendeath", "PF" => "perfect", _ => throw new ArgumentOutOfRangeException(nameof(code))
    }) + ".png";

    internal static string StableIconPath(string code) => MainFile.ResPath + "/images/ui/challenge/" + StableFilename(code);

    private static readonly string[] StableCodes = ["HD", "DT", "NC", "FL", "SD", "PF"];
    private static readonly Lazy<Dictionary<string, Texture2D>> SkinOverrides = new(LoadSkinOverrides);
    internal static Texture2D? SkinIcon(string code) => SkinOverrides.Value.GetValueOrDefault(code);

    private static Dictionary<string, Texture2D> LoadSkinOverrides()
    {
        var overrides = new Dictionary<string, Texture2D>(StringComparer.Ordinal);
        foreach (string code in StableCodes)
        {
            string path = "user://pippi-stable-mod-icons/" + StableFilename(code);
            if (!Godot.FileAccess.FileExists(path)) continue;
            using var file = Godot.FileAccess.Open(path, Godot.FileAccess.ModeFlags.Read);
            if (file == null || file.GetLength() is 0 or > 65536) continue;
            using var image = new Image();
            if (image.LoadPngFromBuffer(file.GetBuffer((long)file.GetLength())) == Error.Ok &&
                image.GetWidth() is > 0 and <= 256 && image.GetHeight() is > 0 and <= 256)
                overrides.Add(code, ImageTexture.CreateFromImage(image));
        }
        return overrides;
    }

    internal static IReadOnlyDictionary<string, Texture2D> ReadStableIcons() =>
        StableCodes.ToDictionary(code => code, code => SkinIcon(code) ?? GD.Load<Texture2D>(StableIconPath(code)));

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
