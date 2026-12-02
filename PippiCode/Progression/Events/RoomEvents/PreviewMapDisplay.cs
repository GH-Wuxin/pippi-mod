using Godot;
using MegaCrit.Sts2.Core.Nodes.Screens.Map;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;

namespace Pippi.PippiCode.Progression.Events;

internal static class PreviewMapDisplay
{
    private const string LegendName = "PippiPreviewLegend";
    private static readonly RoomType[] RoomTypes =
        [RoomType.Event, RoomType.Monster, RoomType.Elite, RoomType.Treasure, RoomType.Shop];

    private static string AssetPath(RoomType room, string suffix) =>
        $"{MainFile.ResPath}/images/ui/preview_map/{room.ToString().ToLowerInvariant()}{suffix}";

    private static Texture2D Icon(RoomType room) => ResourceLoader.Load<Texture2D>(AssetPath(room, ".svg"));

    internal static void ApplyIcons(RoomType room, TextureRect icon, TextureRect outline)
    {
        if (!RoomTypes.Contains(room))
            return;
        icon.Texture = Icon(room);
        outline.Texture = ResourceLoader.Load<Texture2D>(AssetPath(room, "_outline.png"));
    }

    internal static void RefreshLegend(NMapScreen screen, IRunState run)
    {
        var stockLegend = screen.GetNodeOrNull<Control>("MapLegend");
        if (stockLegend == null)
            return;

        var legend = stockLegend.GetNodeOrNull<PanelContainer>(LegendName);
        bool visible = run.Players.Count != 0 && RoomEventProgress.Get(run.Players[0]).RevealedRooms
            .Any(room => room.Act == run.CurrentActIndex);
        if (visible && legend == null)
            legend = AddLegend(stockLegend);
        if (legend != null)
            legend.Visible = visible;
    }

    private static PanelContainer AddLegend(Control stockLegend)
    {
        var legend = new PanelContainer
        {
            Name = LegendName,
            MouseFilter = Control.MouseFilterEnum.Ignore
        };
        var background = new StyleBoxFlat
        {
            BgColor = new Color("adc2be"),
            BorderColor = new Color("587573"),
            BorderWidthLeft = 2,
            BorderWidthRight = 2,
            BorderWidthTop = 2,
            BorderWidthBottom = 2,
            ContentMarginLeft = 12,
            ContentMarginRight = 12,
            ContentMarginTop = 6,
            ContentMarginBottom = 7
        };
        legend.AddThemeStyleboxOverride("panel", background);
        stockLegend.AddChild(legend);
        legend.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.BottomWide);
        legend.OffsetLeft = 20;
        legend.OffsetRight = -20;
        legend.OffsetTop = 8;
        legend.OffsetBottom = 8;

        var content = new VBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        content.AddThemeConstantOverride("separation", 3);
        legend.AddChild(content);

        var font = stockLegend.GetNodeOrNull<Control>("Header")?.GetThemeFont("font");
        var header = MakeLabel(RoomEventProgress.Text("PREVIEW", "LEGEND").GetFormattedText(), 21, font);
        header.HorizontalAlignment = HorizontalAlignment.Center;
        content.AddChild(header);

        var grid = new GridContainer { Columns = 2, MouseFilter = Control.MouseFilterEnum.Ignore };
        grid.AddThemeConstantOverride("h_separation", 9);
        grid.AddThemeConstantOverride("v_separation", 1);
        content.AddChild(grid);
        foreach (var room in RoomTypes)
        {
            var entry = new HBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
            entry.AddThemeConstantOverride("separation", 4);
            entry.AddChild(new TextureRect
            {
                Texture = Icon(room),
                CustomMinimumSize = new Vector2(30, 30),
                ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
                MouseFilter = Control.MouseFilterEnum.Ignore
            });
            entry.AddChild(MakeLabel(RoomEventMap.TypeName(room).GetFormattedText(), 18, font));
            grid.AddChild(entry);
        }
        return legend;
    }

    private static Label MakeLabel(string text, int size, Font? font)
    {
        var label = new Label { Text = text, MouseFilter = Control.MouseFilterEnum.Ignore };
        label.AddThemeColorOverride("font_color", new Color("324847"));
        label.AddThemeFontSizeOverride("font_size", size);
        if (font != null)
            label.AddThemeFontOverride("font", font);
        return label;
    }
}
