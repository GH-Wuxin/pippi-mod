using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using MegaCrit.Sts2.Core.Runs;

namespace Pippi.PippiCode.Difficulty;

/// <summary>Runs only on the persistent in-run top bar; reads the saved challenge flags.</summary>
[HarmonyPatch(typeof(NTopBar), nameof(NTopBar.Initialize))]
internal static class PippiChallengeHud
{
    private const string HudName = "PippiChallengeModHud";
    private const int IconSize = 36;
    private const int Gap = 5;
    private const float BreathingRoom = 18f;

    private static void Postfix(NTopBar __instance, IRunState runState)
    {
        if (__instance.GetNodeOrNull<Control>(HudName) is { } previous)
        {
            __instance.RemoveChild(previous);
            previous.QueueFree();
        }

        if (runState.GameMode != GameMode.Dread)
            return;

        var enabled = ActiveCodes(runState);
        if (enabled.Count == 0)
            return;

        var icons = DreadModPanel.ReadLocalStableIcons();
        var row = new HBoxContainer
        {
            Name = HudName, MouseFilter = Control.MouseFilterEnum.Ignore, FocusMode = Control.FocusModeEnum.None,
            MouseBehaviorRecursive = Control.MouseBehaviorRecursiveEnum.Disabled,
            FocusBehaviorRecursive = Control.FocusBehaviorRecursiveEnum.Disabled,
            Visible = false,
        };
        row.AddThemeConstantOverride("separation", Gap);
        foreach (var code in enabled)
        {
            var tex = code == "HR" ? DreadModPanel.LoadHardRockIcon() : code == "WC" ? DreadModPanel.LoadWhitecarIcon() : icons.GetValueOrDefault(code);
            row.AddChild(Badge(code, tex));
        }
        __instance.AddChild(row);

        Container left = __instance.LeftContainer;
        Container right = __instance.RightContainer;
        int width = enabled.Count * IconSize + (enabled.Count - 1) * Gap;
        bool layoutQueued = false;

        void Reposition()
        {
            layoutQueued = false;
            if (!GodotObject.IsInstanceValid(row) || !row.IsInsideTree())
                return;

            // The native HBoxes are much wider than their contents. Base the safe gap
            // on the actual laid-out children (including pp, potion slots, timer, map).
            float min = left.Position.X + ChildrenEdge(left, trailing: true) + BreathingRoom;
            float max = right.Position.X + ChildrenEdge(right, trailing: false) - BreathingRoom - width;
            row.Visible = max >= min;
            if (!row.Visible)
                return; // Avoid covering controls on narrow or heavily modded layouts.

            float target = __instance.Size.X * .62f - width / 2f;
            row.Position = new Vector2(Math.Clamp(target, min, max), 22f);
            row.Size = new Vector2(width, IconSize);
        }

        void QueueLayout()
        {
            if (layoutQueued || !GodotObject.IsInstanceValid(row) || !row.IsInsideTree())
                return;
            layoutQueued = true;
            Callable.From(Reposition).CallDeferred();
        }

        left.SortChildren += QueueLayout;
        right.SortChildren += QueueLayout;
        __instance.Resized += QueueLayout;
        row.TreeExiting += () =>
        {
            left.SortChildren -= QueueLayout;
            right.SortChildren -= QueueLayout;
            __instance.Resized -= QueueLayout;
        };
        QueueLayout();
    }

    private static float ChildrenEdge(Container container, bool trailing)
    {
        var visible = container.GetChildren().OfType<Control>().Where(child => child.Visible);
        return trailing
            ? visible.Select(child => child.Position.X + child.Size.X).DefaultIfEmpty(0f).Max()
            : visible.Select(child => child.Position.X).DefaultIfEmpty(container.Size.X).Min();
    }

    private static List<string> ActiveCodes(IRunState run)
    {
        List<string> result = [];
        if (HardRockLobby.Active(run)) result.Add("HR");
        if (PippiChallengeModes.Hidden(run)) result.Add("HD");
        if (PippiChallengeModes.Nightcore(run)) result.Add("NC");
        else if (PippiChallengeModes.DoubleTime(run)) result.Add("DT");
        if (PippiChallengeModes.Flashlight(run)) result.Add("FL");
        if (PippiChallengeModes.Perfect(run)) result.Add("PF");
        else if (PippiChallengeModes.OneHp(run)) result.Add("SD");
        if (PippiChallengeModes.Whitecar(run)) result.Add("WC");
        return result;
    }

    private static Control Badge(string code, Texture2D? texture)
    {
        if (texture != null)
            return new TextureRect
            {
                Texture = texture, CustomMinimumSize = new Vector2(IconSize, IconSize),
                ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
                MouseFilter = Control.MouseFilterEnum.Ignore, FocusMode = Control.FocusModeEnum.None,
            };

        var label = new Label
        {
            Text = code, CustomMinimumSize = new Vector2(IconSize, IconSize),
            HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center,
            MouseFilter = Control.MouseFilterEnum.Ignore, FocusMode = Control.FocusModeEnum.None,
        };
        label.AddThemeFontSizeOverride("font_size", 17);
        label.AddThemeColorOverride("font_color", new Color("f9efdc"));
        label.AddThemeColorOverride("font_outline_color", new Color("211c28"));
        label.AddThemeConstantOverride("outline_size", 6);
        return label;
    }
}
