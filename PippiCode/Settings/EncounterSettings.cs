using BaseLib.Utils;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Saves.Runs;

namespace Pippi.PippiCode.Settings;

[Flags]
internal enum ExcludedEncounter
{
    None = 0,
    Ancients = 1,
    Monsters = 2,
    Elites = 4,
    Bosses = 8,
    Ppy = 16,
    Events = 32
}

// Only used in the host's begin-run packet. The run stores one value, without
// adding visible modifiers or changing Neow's gifts.
public sealed class PippiEncounterSelection : ModifierModel
{
    [SavedProperty]
    public int PippiExcludedEncounters { get; set; }
}

internal static class EncounterSettings
{
    private static SavedSpireField<IRunState, int>? _excluded;

    internal static void Initialize() => _excluded = new(() => 0, "ExcludedEncountersV1");

    internal static ExcludedEncounter Configured =>
        (PippiAudioSettings.ExcludePippiAncients ? ExcludedEncounter.Ancients : 0) |
        (PippiAudioSettings.ExcludePippiMonsters ? ExcludedEncounter.Monsters : 0) |
        (PippiAudioSettings.ExcludePippiElites ? ExcludedEncounter.Elites : 0) |
        (PippiAudioSettings.ExcludePippiBosses ? ExcludedEncounter.Bosses : 0) |
        (PippiAudioSettings.ExcludePippiEvents ? ExcludedEncounter.Events : 0) |
        (PippiAudioSettings.ExcludePpy ? ExcludedEncounter.Ppy : 0);

    internal static void Start(RunState run, ExcludedEncounter excluded)
    {
        if (_excluded != null && excluded != ExcludedEncounter.None && !run.IsCustomGame &&
            run.GameMode is GameMode.Standard or GameMode.Dread &&
            run.Players.Any(player => player.Character is Character.Pippi))
            _excluded[run] = (int)excluded;
    }

    internal static bool Blocks(IRunState run, ExcludedEncounter kind) =>
        _excluded != null && (_excluded[run] & (int)kind) != 0;
}
