using BaseLib.Config;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Nodes.GodotExtensions;
using MegaCrit.Sts2.Core.Nodes.Screens.Settings;

namespace Pippi.PippiCode.Settings;

// Use the game's tab manager for input, scrolling, focus and switching. The same
// config object persists settings in the main menu and in an active run.
[HarmonyPatch(typeof(NSettingsTabManager), nameof(NSettingsTabManager._Ready))]
internal static class PippiSettingsTab
{
    private static void Postfix(NSettingsTabManager __instance,
        Dictionary<NSettingsTab, NSettingsPanel> ____tabs)
    {
        if (__instance.HasNode("PippiTab") || ModConfigRegistry.Get<PippiAudioSettings>() is not { } config) return;
        var template = __instance.GetNode<NSettingsTab>("Sound");
        var original = ____tabs[template];
        var parent = original.GetParent();
        var content = original.GetNode<VBoxContainer>("VBoxContainer");
        var tab = (NSettingsTab)template.Duplicate((int)Node.DuplicateFlags.Scripts);
        tab.Name = "PippiTab";
        var face = tab.GetNode<TextureRect>("TabImage");
        face.Material = (Material)face.Material.Duplicate();
        var panel = new NSettingsPanel { Name = "PippiSettings", Visible = false, Position = original.Position,
            Size = original.Size, CustomMinimumSize = original.CustomMinimumSize, MouseFilter = original.MouseFilter };
        var options = new VBoxContainer { Name = "VBoxContainer", Position = content.Position,
            Size = content.Size, CustomMinimumSize = content.CustomMinimumSize };
        options.AddThemeConstantOverride("separation",content.GetThemeConstant("separation"));
        panel.AddChild(options);
        parent.AddChild(panel);
        config.SetupConfigUI(options);
        var refresh = AccessTools.Method(typeof(NSettingsPanel), "RefreshSize").CreateDelegate<Action>(panel);
        Callable.From(refresh).CallDeferred();
        __instance.AddChild(tab);
        __instance.MoveChild(tab, __instance.GetNode<NSettingsTab>("Input").GetIndex()+1);
        tab.SetLabel("Pippi");
        var select = AccessTools.Method(typeof(NSettingsTabManager), "SwitchTabTo")
            .CreateDelegate<Action<NSettingsTab>>(__instance);
        tab.Connect(NClickableControl.SignalName.Released, Callable.From(select));
        ____tabs.Add(tab,panel);
    }
}
