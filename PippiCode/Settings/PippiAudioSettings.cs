using BaseLib.Config;
using BaseLib.Config.UI;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.addons.mega_text;
using MegaCrit.Sts2.Core.Nodes.Screens.Settings;

namespace Pippi.PippiCode.Settings;

internal sealed class PippiAudioSettings : SimpleModConfig
{
    [ConfigHoverTip(true)]
    public static bool LightMode { get; set; } = true;

    [ConfigHoverTip(true)]
    public static bool PippiAncientsOnly { get; set; }

    [ConfigHoverTip(true)]
    public static bool PippiBossesOnly { get; set; }

    [ConfigHoverTip(true)]
    public static bool FastSolo { get; set; }

    [ConfigHoverTip(true)]
    public static bool FastParty { get; set; } = true;

    private static int _beatmapVolume = 72;
    internal static event Action<int>? BeatmapVolumeChanged;

    [ConfigHideInUI] // Shown in the game's Sound settings.
    public static int BeatmapVolume
    {
        get => _beatmapVolume;
        set
        {
            int percent = Math.Clamp(value, 0, 100);
            if (percent == _beatmapVolume) return;
            _beatmapVolume = percent;
            BeatmapVolumeChanged?.Invoke(percent);
        }
    }

    private void SetFromSlider(double value)
    {
        int percent = (int)Math.Round(value);
        if (percent == BeatmapVolume) return;
        BeatmapVolume = percent;
        Changed();
        SaveDebounced();
    }

    internal void AddVolumeRow(MarginContainer sfxRow, NSettingsSlider sfxSlider)
    {
        var rows = sfxRow.GetParent();
        if (rows.HasNode("PippiBeatmapVolume")) return;

        var slider = new BeatmapVolumeSlider
        {
            Name = "BeatmapSlider",
            CustomMinimumSize = sfxSlider.CustomMinimumSize,
            SizeFlagsHorizontal = sfxSlider.SizeFlagsHorizontal,
            SizeFlagsVertical = sfxSlider.SizeFlagsVertical,
            FocusMode = sfxSlider.FocusMode
        };
        // Copy the stock visuals without the SFX slider's volume-changing signal connections.
        const int copyScene = (int)(Node.DuplicateFlags.Scripts | Node.DuplicateFlags.UseInstantiation);
        foreach (string child in new[] { "Slider", "SliderValue", "SelectionReticle" })
            slider.AddChild(sfxSlider.GetNode(child).Duplicate(copyScene));
        var label = (MegaRichTextLabel)sfxRow.GetNode<MegaRichTextLabel>("Label").Duplicate((int)Node.DuplicateFlags.Scripts);
        var row = new NConfigOptionRow(ModPrefix, "PippiBeatmapVolume", label, slider);
        slider.VolumeEdited += SetFromSlider;
        row.Ready += () => label.Text = GetLabelText(nameof(BeatmapVolume));

        int nextIndex = sfxRow.GetIndex() + 1;
        var divider = nextIndex < rows.GetChildCount() ? rows.GetChild(nextIndex) as ColorRect : null;
        sfxRow.AddSibling(row);
        if (divider != null) sfxRow.AddSibling(divider.Duplicate(0));
    }
}

[HarmonyPatch(typeof(NSettingsPanel), nameof(NSettingsPanel._Ready))]
internal static class PippiSoundSettingsPanel
{
    private static void Prefix(NSettingsPanel __instance)
    {
        if (__instance.GetNodeOrNull<NSettingsSlider>("VBoxContainer/SfxVolume/SfxSlider") is { } slider)
            ModConfigRegistry.Get<PippiAudioSettings>()?.AddVolumeRow(slider.GetParent<MarginContainer>(), slider);
    }
}
