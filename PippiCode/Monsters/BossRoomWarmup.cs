using HarmonyLib;
using MegaCrit.Sts2.Core.Assets;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Runs;
using Pippi.PippiCode.Act4;

namespace Pippi.PippiCode.Monsters;

// Only warm the boss actually adjacent to this camp. Don't create an encounter,
// generate a background, advance RNG, or block the player while assets load.
// The game's own asset cache handles duplicate requests, fast exits and eviction.
[HarmonyPatch(typeof(NRestSiteRoom), nameof(NRestSiteRoom._Ready))]
internal static class BossRoomWarmup
{
    private static void Postfix()
    {
        if (!PreloadManager.Enabled || RunManager.Instance.DebugOnlyGetState() is not { } run ||
            run.CurrentMapCoord is not { } coord || run.Map?.BossMapPoint is not { } boss ||
            !run.Map.GetPointsInRow(coord.row).Any(point => point.coord == coord && point.Children.Contains(boss)))
            return;
        Warm(run.Act.BossEncounter);
    }

    private static void Warm(EncounterModel boss)
    {
        if (boss is not (MainMenuEncounter or ChirouFight or TaikoFinalFight or PpyEncounter)) return;
        var paths = boss.ExtraAssetPaths.Concat(boss.AllPossibleMonsters.SelectMany(m => m.AssetPaths))
            .Distinct(StringComparer.Ordinal).ToArray();
        var session = PreloadManager.Cache.CreateSession("Pippi boss at camp", paths);
        TaskHelper.RunSafely(NAssetLoader.Instance.LoadInTheBackground(session));
    }
}
