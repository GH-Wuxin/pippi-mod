using System.Reflection.Emit;
using HarmonyLib;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Events;
using MegaCrit.Sts2.Core.Models.Relics;
using MegaCrit.Sts2.Core.Runs;

namespace Pippi.PippiCode.Difficulty;

internal static class PippiPerfectRelics
{
    // These vanilla relics have no meaningful positive effect with a fixed maximum of 1 HP.
    // Lee's Waffle and other healing/secondary benefits are intentionally out of scope.
    private static bool OnlyGrowsMaxHp(RelicModel relic) =>
        relic is Strawberry or Pear or Mango or DragonFruit or LoomingFruit or
            NutritiousOyster or StoneHumidifier or FakeMango or DarkstonePeriapt or
            ChosenCheese or BigMushroom;

    // The non-virtual eligibility wrapper is consulted by both RelicGrabBag and
    // all Ancient pool selection (Neow via IsAllowedAtNeow on these specific relics).
    // Leave ModelDb and the shared catalog untouched.
    [HarmonyPatch(typeof(RelicModel), nameof(RelicModel.IsAllowed))]
    private static class ExcludeFromRunPools
    {
        private static void Postfix(RelicModel __instance, IRunState runState, ref bool __result)
        {
            if (__result && OnlyGrowsMaxHp(__instance) && PippiChallengeModes.Perfect(runState))
                __result = false;
        }
    }

    // The fake Merchant draws directly from a private fixed array and does not
    // handle IsAllowed. Filter a per-call copy BEFORE its native shuffle/take;
    // this also removes the item from rewards for fighting that merchant.
    [HarmonyPatch(typeof(FakeMerchant), "BeforeEventStarted")]
    private static class ExcludeFromFakeMerchant
    {
        private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
        {
            var inventory = AccessTools.Field(typeof(FakeMerchant), "_inventoryRelics");
            var filter = AccessTools.Method(typeof(ExcludeFromFakeMerchant), nameof(Filter));
            foreach (var instruction in instructions)
            {
                yield return instruction;
                if (instruction.opcode == OpCodes.Ldsfld && Equals(instruction.operand, inventory))
                {
                    yield return new CodeInstruction(OpCodes.Ldarg_0);
                    yield return new CodeInstruction(OpCodes.Call, filter);
                }
            }
        }

        private static RelicModel[] Filter(RelicModel[] relics, FakeMerchant merchant) =>
            merchant.Owner is { } player && PippiChallengeModes.Perfect(player.RunState)
                ? relics.Where(relic => !OnlyGrowsMaxHp(relic)).ToArray()
                : relics;
    }
}
