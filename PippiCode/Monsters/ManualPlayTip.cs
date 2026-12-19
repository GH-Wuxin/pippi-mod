using Godot;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization;

namespace Pippi.PippiCode.Monsters;

internal static class ManualPlayTip
{
    internal static IHoverTip Create() => new HoverTip(
        new LocString("powers","PIPPI-MANUAL.title"),new LocString("powers","PIPPI-MANUAL.description"),
        ResourceLoader.Load<Texture2D>("res://Pippi/images/ui/hands/pippi_point.png"));
}
