using BaseLib.Config;
using BaseLib.Config.UI;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.addons.mega_text;
using MegaCrit.Sts2.Core.Assets;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using MegaCrit.Sts2.Core.Nodes.GodotExtensions;
using MegaCrit.Sts2.Core.Nodes.Screens.MainMenu;
using MegaCrit.Sts2.Core.Nodes.Screens.Settings;

namespace Pippi.PippiCode.Settings;

[HarmonyPatch(typeof(NSettingsScreen), "OnSubmenuShown")]
internal static class PippiSettingsEntry
{
    internal static string Title => LocManager.Instance.Language == "zhs" ? "Pippi 设置" : "Pippi Settings";

    private static void Postfix(NSettingsScreen __instance)
    {
        // Other settings frameworks can move their rows each time this screen is shown.
        Callable.From(() =>
        {
            if (GodotObject.IsInstanceValid(__instance) && __instance.IsVisibleInTree())
                PlaceEntry(__instance);
        }).CallDeferred();
    }

    private static void PlaceEntry(NSettingsScreen screen)
    {
        if (screen.GetNodeOrNull<NSettingsPanel>("%GeneralSettings") is not { } panel ||
            screen.GetParent() is not NSubmenuStack stack) return;
        var rows = panel.Content;
        if (rows.GetNodeOrNull<MarginContainer>("Modding") is not { } template ||
            rows.GetNodeOrNull<ColorRect>("ModdingDivider") is not { } anchor) return;

        var row = rows.GetNodeOrNull<MarginContainer>("PippiSettingsRow");
        var divider = rows.GetNodeOrNull<ColorRect>("PippiSettingsDivider");
        if (row == null)
        {
            // Duplicate visuals and scripts only. The native button's Released signal opens Modding.
            row = (MarginContainer)template.Duplicate((int)Node.DuplicateFlags.Scripts);
            row.Name = "PippiSettingsRow";
            row.UniqueNameInOwner = false;
            row.Visible = true;
            var button = row.GetNode<NButton>("ModdingButton");
            button.Name = "PippiSettingsButton";
            button.UniqueNameInOwner = false;
            divider = (ColorRect)anchor.Duplicate(0);
            divider.Name = "PippiSettingsDivider";
            divider.UniqueNameInOwner = false;
            divider.Visible = true;
            rows.AddChild(divider);
            rows.AddChild(row);
            row.GetNode<MegaRichTextLabel>("Label").Text = Title;
            button.GetNode<MegaLabel>("Label").SetTextAutoSize(LocManager.Instance.Language == "zhs" ? "打开" : "Open");
            // The stock mod manager is disabled in a run. Our own preferences stay available.
            button.Enable();
            button.Connect(NClickableControl.SignalName.Released, Callable.From<NButton>(_ =>
            {
                if (stack.Peek() != screen) return;
                var menu = new PippiSettingsMenu { Name = "PippiSettings", Visible = false };
                stack.AddChild(menu);
                stack.Push(menu);
            }));
        }

        if (divider == null || (row.GetIndex() + 1 == anchor.GetIndex() && divider.GetIndex() + 1 == row.GetIndex())) return;
        MoveBefore(row, anchor);
        MoveBefore(divider, row);
        AccessTools.Method(typeof(NSettingsPanel), "RefreshSize").Invoke(panel, null);
        AccessTools.Method(typeof(NSettingsPanel), "UpdateNavigation").Invoke(panel, null);

        void MoveBefore(Node child, Node next) =>
            rows.MoveChild(child, next.GetIndex() - (child.GetIndex() < next.GetIndex() ? 1 : 0));
    }
}

internal sealed partial class PippiSettingsMenu : NSubmenu
{
    private readonly PippiAudioSettings _config = ModConfigRegistry.Get<PippiAudioSettings>()!;
    private readonly VBoxContainer _options = new() { Name = "VBoxContainer", MouseFilter = MouseFilterEnum.Ignore };
    protected override Control? InitialFocusedControl =>
        _options.GetNodeOrNull<NConfigOptionRow>(nameof(PippiAudioSettings.PlayMode))?.SettingControl;

    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        var title = ModConfig.CreateRawLabelControl($"[center]{PippiSettingsEntry.Title}[/center]", 42);
        title.Name = "PippiSettingsTitle";
        AddChild(title);
        title.SetAnchorsAndOffsetsPreset(LayoutPreset.TopWide);
        title.OffsetTop = 24;
        title.OffsetBottom = 106;

        var scroll = new NNativeScrollableContainer(114, 24);
        AddChild(scroll);
        scroll.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        scroll.AnchorLeft = scroll.AnchorRight = 0.5f;
        scroll.OffsetLeft = -540;
        scroll.OffsetRight = 600;
        scroll.AttachContent(_options);
        _options.SetAnchorsAndOffsetsPreset(LayoutPreset.TopWide);
        _options.AddThemeConstantOverride("separation", 8);
        _config.SetupConfigUI(_options);
        scroll.DisableScrollingIfContentFits();
        scroll.InstantlyScrollToTop();

        var back = PreloadManager.Cache.GetScene(SceneHelper.GetScenePath("ui/back_button")).Instantiate<NBackButton>();
        back.Name = "BackButton";
        AddChild(back);
        ConnectSignals();
    }

    public override void OnSubmenuClosed()
    {
        base.OnSubmenuClosed();
        _config.Save();
        QueueFree();
    }
}

// BaseLib restores a remembered mod ID even if the mod has since left its list.
[HarmonyPatch(typeof(NModConfigSubmenu), "OnSubmenuShown")]
internal static class PippiPreviousConfigSelection
{
    private static void Prefix()
    {
        var previous = ModConfigRegistry.Get("BaseLib")?.GetType().GetProperty("LastModConfigModId");
        if (previous is { CanRead: true, CanWrite: true } && previous.GetValue(null) is MainFile.ModId)
            previous.SetValue(null, "BaseLib");
    }
}
