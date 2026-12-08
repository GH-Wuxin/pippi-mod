using BaseLib.Abstracts;
using BaseLib.Patches.Content;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Encounters;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Acts;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;
using Pippi.PippiCode.Settings;

namespace Pippi.PippiCode.Monsters;

public abstract class PippiFirstActEncounter() : CustomEncounterModel(RoomType.Monster)
{
    public override bool IsValidForAct(ActModel act) => act is Overgrowth or Underdocks;
}

public abstract class ApproachBugEncounter : PippiFirstActEncounter
{
    [CustomEnum] public static EncounterTag ApproachCircles = default;

    public override IEnumerable<EncounterTag> Tags => [ApproachCircles];
    public override IEnumerable<MonsterModel> AllPossibleMonsters => [ModelDb.Monster<ApproachBug>()];

    protected static ApproachBug Bug(bool second = false)
    {
        var bug = (ApproachBug)ModelDb.Monster<ApproachBug>().ToMutable();
        bug.Second = second;
        return bug;
    }
}

public sealed class ApproachBugWeak : ApproachBugEncounter
{
    public override bool IsWeak => true;
    protected override IReadOnlyList<(MonsterModel, string?)> GenerateMonsters() => [(Bug(), null)];
}

public sealed class ApproachBugsNormal : ApproachBugEncounter
{
    protected override IReadOnlyList<(MonsterModel, string?)> GenerateMonsters() =>
        [(Bug(), null), (Bug(second: true), null)];
}

// BaseLib adds these entries to the act's cached catalogue, also used by the
// bestiary. Filter only the returned draw pools, never that shared catalogue.
// The native grab bags still own weights, tag avoidance, discovery and saves.
internal static class PippiFirstActPools
{
    [ThreadStatic] private static RunState? generating;

    [HarmonyPatch(typeof(ActModel), nameof(ActModel.GenerateRooms), [typeof(RunState)])]
    private static class Generating
    {
        private static void Prefix(RunState __0, out RunState? __state)
        {
            __state = generating;
            generating = __0;
        }

        private static void Finalizer(RunState? __state) => generating = __state;
    }

    [HarmonyPatch(typeof(ActModel), nameof(ActModel.AllWeakEncounters), MethodType.Getter)]
    private static class Weak
    {
        private static void Postfix(ActModel __instance, ref IEnumerable<EncounterModel> __result) =>
            Filter(__instance, ExcludedEncounter.Monsters, ref __result);
    }

    [HarmonyPatch(typeof(ActModel), nameof(ActModel.AllRegularEncounters), MethodType.Getter)]
    private static class Regular
    {
        private static void Postfix(ActModel __instance, ref IEnumerable<EncounterModel> __result) =>
            Filter(__instance, ExcludedEncounter.Monsters, ref __result);
    }

    [HarmonyPatch(typeof(ActModel), nameof(ActModel.AllEliteEncounters), MethodType.Getter)]
    private static class Elite
    {
        private static void Postfix(ActModel __instance, ref IEnumerable<EncounterModel> __result) =>
            Filter(__instance, ExcludedEncounter.Elites, ref __result);
    }

    [HarmonyPatch(typeof(ActModel), nameof(ActModel.AllBossEncounters), MethodType.Getter)]
    private static class Boss
    {
        private static void Postfix(ActModel __instance, ref IEnumerable<EncounterModel> __result) =>
            Filter(__instance, ExcludedEncounter.Bosses, ref __result);
    }

    private static void Filter(ActModel act, ExcludedEncounter kind, ref IEnumerable<EncounterModel> pool)
    {
        if (act is not (Overgrowth or Underdocks or Hive or Glory)) return;
        var run = generating ?? RunManager.Instance.DebugOnlyGetState();
        int index = act is Glory ? 2 : act is Hive ? 1 : 0;
        if (run == null || run.Acts.Count <= index || run.Acts[index].Id != act.Id ||
            run.GameMode is not (GameMode.Standard or GameMode.Dread) ||
            run.IsCustomGame || !run.Players.Any(p => p.Character is Character.Pippi) ||
            EncounterSettings.Blocks(run, kind))
            pool = pool.Where(e => e is not (PippiFirstActEncounter or RattleOniFight or MainMenuEncounter or PippiHiveEncounter or HiveEliteEncounter or LateEncounter));
    }
}
