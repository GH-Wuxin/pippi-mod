using BaseLib.Config;
using BaseLib.Config.UI;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.addons.mega_text;
using MegaCrit.Sts2.Core.Nodes.Screens.Settings;

namespace Pippi.PippiCode.Settings;

internal enum BeatmapListeningMode { OwnOnly, PreferOwn, Everyone }
internal enum PippiMode { Ranked, Loved }

internal sealed class PippiAudioSettings : SimpleModConfig
{
    // Keep a single persisted key so existing settings and older builds agree.
    [ConfigHideInUI]
    public static bool LightMode { get; set; } = true;

    [ConfigIgnore]
    public static PippiMode PlayMode
    {
        get => LightMode ? PippiMode.Ranked : PippiMode.Loved;
        set => LightMode = value != PippiMode.Loved;
    }

    // Keep the existing config keys. Neither switch can displace a checked one.
    private enum EncounterChoice { Default, Always, Never }
    private static EncounterChoice _ancients, _bosses;

    private static void SetChoice(ref EncounterChoice current, EncounterChoice choice, bool enabled)
    {
        if (current == EncounterChoice.Default || current == choice)
            current = enabled ? choice : EncounterChoice.Default;
    }

    [ConfigHoverTip(true)]
    public static bool PippiAncientsOnly
    {
        get => _ancients == EncounterChoice.Always;
        set => SetChoice(ref _ancients, EncounterChoice.Always, value);
    }

    [ConfigHoverTip(true)]
    public static bool PippiBossesOnly
    {
        get => _bosses == EncounterChoice.Always;
        set => SetChoice(ref _bosses, EncounterChoice.Always, value);
    }

    [ConfigHoverTip(true)]
    public static bool ExcludePippiAncients
    {
        get => _ancients == EncounterChoice.Never;
        set => SetChoice(ref _ancients, EncounterChoice.Never, value);
    }

    [ConfigHoverTip(true)]
    public static bool ExcludePippiMonsters { get; set; }

    [ConfigHoverTip(true)]
    public static bool ExcludePippiElites { get; set; }

    [ConfigHoverTip(true)]
    public static bool ExcludePippiBosses
    {
        get => _bosses == EncounterChoice.Never;
        set => SetChoice(ref _bosses, EncounterChoice.Never, value);
    }

    [ConfigHoverTip(true)]
    public static bool ExcludePpy { get; set; }

    [ConfigHoverTip(true)]
    public static bool ExcludePippiEvents { get; set; }

    public override bool VisibleInModList() => false;
    internal static void AdjustVolume(double value) => ModConfigRegistry.Get<PippiAudioSettings>()?.SetFromSlider(value);
    internal static void NextListeningMode()
    {
        BeatmapListening = (BeatmapListeningMode)(((int)BeatmapListening + 1) % 3);
        if (ModConfigRegistry.Get<PippiAudioSettings>() is { } settings)
        {
            settings.Changed();
            settings.SaveDebounced();
        }
    }

    [ConfigHoverTip(true)]
    public static bool FastSolo { get; set; }

    [ConfigHoverTip(true)]
    public static bool FastParty { get; set; } = true;

    public override void SetupConfigUI(Control optionContainer)
    {
        // Add the view of LightMode before BaseLib connects keyboard/controller focus.
        var mode = CreateDropdownOption(typeof(PippiAudioSettings).GetProperty(nameof(PlayMode))!, addHoverTip: true);
        optionContainer.AddChild(mode);
        optionContainer.AddChild(CreateDividerControl());
        base.SetupConfigUI(optionContainer);
        var rows = optionContainer.FindChildren("*", "", true, false).OfType<NConfigOptionRow>()
            .ToDictionary(row => row.Name.ToString());
        Bind(rows[nameof(PippiAncientsOnly)], () => _ancients, EncounterChoice.Always);
        Bind(rows[nameof(ExcludePippiAncients)], () => _ancients, EncounterChoice.Never);
        Bind(rows[nameof(PippiBossesOnly)], () => _bosses, EncounterChoice.Always);
        Bind(rows[nameof(ExcludePippiBosses)], () => _bosses, EncounterChoice.Never);
    }

    private void Bind(NConfigOptionRow row, Func<EncounterChoice> current, EncounterChoice choice)
    {
        var box = (NConfigTickbox)row.SettingControl;
        void Refresh()
        {
            bool enabled = current() == EncounterChoice.Default || current() == choice;
            box.IsTicked = current() == choice;
            box.SetEnabled(enabled);
            row.Modulate = enabled ? Colors.White : new Color(1, 1, 1, 0.45f);
        }
        void OnChanged(object? sender, EventArgs args) => Refresh();

        void Attach()
        {
            ConfigChanged += OnChanged;
            OnConfigReloaded += Refresh;
            Refresh();
        }
        row.TreeExiting += () =>
        {
            ConfigChanged -= OnChanged;
            OnConfigReloaded -= Refresh;
        };
        if (row.IsNodeReady()) Attach();
        else row.Ready += Attach;
    }

    private static BeatmapListeningMode _beatmapListening = BeatmapListeningMode.PreferOwn;
    internal static event Action? BeatmapListeningChanged;

    // Local playback only. This preference does not affect battle rules.
    [ConfigHoverTip(true)]
    public static BeatmapListeningMode BeatmapListening
    {
        get => _beatmapListening;
        set
        {
            var mode = Enum.IsDefined(value) ? value : BeatmapListeningMode.PreferOwn;
            if (mode == _beatmapListening) return;
            _beatmapListening = mode;
            BeatmapListeningChanged?.Invoke();
        }
    }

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
