using Godot;
using MegaCrit.Sts2.Core.Nodes.Screens.Map;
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
        if (run.Act.SecondBossEncounter is { } second) Warm(second);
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

// Start once the map is ready, before a first deletion or boss entry. Keep
// resources on the run so the cache is released on exit, including abandons.
[HarmonyPatch(typeof(NMapScreen), nameof(NMapScreen.SetMap))]
internal static class PippiStageCache
{
    private const string Vfx = MainFile.ResPath + "/scenes/vfx/";

    private static void Postfix(RunState ____runState)
    {
        if (DisplayServer.GetName() == "headless" || NRun.Instance is not { } root) return;
        var act = ____runState.Act;
        Callable.From(() =>
        {
            if (!GodotObject.IsInstanceValid(root) || !root.IsInsideTree() || root.IsQueuedForDeletion()) return;
            try
            {
                var cache = root.GetNodeOrNull<Node>("PippiWarmup");
                if (cache == null)
                {
                    cache = GD.Load<PackedScene>(Vfx + "warmup.tscn").Instantiate();
                    root.AddChild(cache);
                    foreach (var scene in new[] { "command_delete", "purge", "song_delete" })
                        cache.Call("request", Vfx + scene + ".tscn");
                }

                // On a double-boss map Taiko occupies the second slot.
                foreach (var encounter in new[] { act.BossEncounter, act.SecondBossEncounter })
                {
                    if (encounter is not (MainMenuEncounter or ChirouFight or TaikoFinalFight or PpyEncounter)) continue;
                    foreach (var path in encounter.ExtraAssetPaths.Where(p => p.EndsWith(".tscn", StringComparison.Ordinal)))
                        cache.Call("request", path);
                }
            }
            catch (Exception ex)
            {
                MainFile.Logger.Warn($"Pippi visual preload skipped. {ex.Message}");
            }
        }).CallDeferred();
    }
}
