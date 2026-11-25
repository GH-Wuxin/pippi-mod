using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using MegaCrit.Sts2.Core.Map;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Runs;

namespace Pippi.PippiCode.Difficulty;

internal static class WhitecarMap
{
    // Patch the native count, not a completed grid. This affects encounter generation and
    // every route in the standard/Spoils maps; vanilla still owns multiplayer and both bosses.
    [HarmonyPatch(typeof(ActModel), nameof(ActModel.GetNumberOfRooms))]
    private static class ExtendActiveActs
    {
        private static void Postfix(ActModel __instance, ref int __result)
        {
            var run = RunManager.Instance.DebugOnlyGetState();
            if (run != null && PippiChallengeModes.Whitecar(run) && run.Acts.Any(act => ReferenceEquals(act, __instance)))
                __result += 3;
        }
    }

    // Golden Compass uses a fixed native list, not ActModel.GetNumberOfRooms.
    // Insert before the last campfire without modifying its preset or consuming RNG.
    [HarmonyPatch(typeof(GoldenPathActMap), MethodType.Constructor, typeof(IRunState))]
    private static class GoldenPath
    {
        private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> body)
        {
            var toList = AccessTools.Method(typeof(Enumerable), nameof(Enumerable.ToList), null, [typeof(MapPointType)]);
            var add = AccessTools.DeclaredMethod(typeof(GoldenPath), nameof(Extend));
            foreach (var op in body)
            {
                yield return op;
                if (!op.Calls(toList)) continue;
                yield return new CodeInstruction(OpCodes.Ldarg_1);
                yield return new CodeInstruction(OpCodes.Call, add);
            }
        }
        private static List<MapPointType> Extend(List<MapPointType> rooms, IRunState run)
        {
            if (PippiChallengeModes.Whitecar(run))
                rooms.InsertRange(rooms.Count - 1, [MapPointType.Monster, MapPointType.Unknown, MapPointType.Monster]);
            return rooms;
        }
    }
}
