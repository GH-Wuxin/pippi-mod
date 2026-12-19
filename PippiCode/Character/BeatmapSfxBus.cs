using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Audio.Debug;
using MegaCrit.Sts2.Core.Saves;

namespace Pippi.PippiCode.Character;

[HarmonyPatch(typeof(NDebugAudioManager), nameof(NDebugAudioManager.SetSfxAudioVolume))]
internal static class BeatmapSfxBus
{
    private const string BusName = "PippiBeatmapSfx";
    private const string ChartBus = "PippiLightChartAudio";

    // Both rulesets use the chart bus for local Pippi listeners. Native Master
    // still attenuates it and the per-cue mod slider remains independent.
    internal static string GetChartBus()
    {
        if (AudioServer.GetBusIndex(ChartBus) < 0)
        {
            int index = AudioServer.BusCount;
            AudioServer.AddBus();
            AudioServer.SetBusName(index, ChartBus);
            AudioServer.SetBusSend(index, "Master");
            AudioServer.SetBusVolumeDb(index, 0);
        }
        return ChartBus;
    }

    internal static string GetOrCreate()
    {
        int index = AudioServer.GetBusIndex(BusName);
        if (index < 0)
        {
            index = AudioServer.BusCount;
            AudioServer.AddBus();
            AudioServer.SetBusName(index, BusName);
            AudioServer.SetBusSend(index, "Master");
        }
        ApplySfxVolume(index);
        return BusName;
    }

    private static void Postfix()
    {
        int index = AudioServer.GetBusIndex(BusName);
        if (index >= 0) ApplySfxVolume(index);
    }

    private static void ApplySfxVolume(int index)
    {
        // The game's ambience slider also writes to its Godot SFX bus. Use the saved SFX level and its native curve.
        float volume = SaveManager.Instance.SettingsSave.VolumeSfx;
        AudioServer.SetBusVolumeDb(index, Mathf.LinearToDb(volume * volume));
    }
}
