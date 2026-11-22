using MegaCrit.Sts2.Core.Nodes.Screens.Settings;

namespace Pippi.PippiCode.Settings;

internal sealed partial class BeatmapVolumeSlider : NSettingsSlider
{
    internal event Action<double>? VolumeEdited;

    public override void _Ready()
    {
        ConnectSignals();
        _slider.Step = 1;
        _slider.SetValueWithoutAnimation(PippiAudioSettings.BeatmapVolume);
        _slider.ValueChanged += value => VolumeEdited?.Invoke(value);
        VisibilityChanged += () =>
        {
            if (IsVisibleInTree()) _slider.SetValueWithoutAnimation(PippiAudioSettings.BeatmapVolume);
        };
    }
}
