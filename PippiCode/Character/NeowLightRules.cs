using System.Reflection;
using HarmonyLib;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Events;
using MegaCrit.Sts2.Core.Runs;

namespace Pippi.PippiCode.Character;

[HarmonyPatch]
internal static class NeowLightRules
{
    private static IEnumerable<MethodBase> TargetMethods()
    {
        yield return AccessTools.PropertyGetter(typeof(Neow), "InitialDescription");
        yield return AccessTools.Method(typeof(Neow), "GenerateInitialOptions");
        yield return AccessTools.Method(typeof(Neow), "GenerateNeowModifiers");
    }

    // Neow changes both her page and her gifts when the run has any modifiers.
    // Light records Pippi's rules in the save and has no gift of its own.
    private static IReadOnlyList<ModifierModel> GiftModifiers(IRunState run)
    {
        var modifiers = run.Modifiers;
        return modifiers.Any(LightMode.IsPippiConfig)
            ? modifiers.Where(m => !LightMode.IsPippiConfig(m)).ToArray()
            : modifiers;
    }

    private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions) =>
        Transpilers.MethodReplacer(instructions,
            AccessTools.PropertyGetter(typeof(IRunState), nameof(IRunState.Modifiers)),
            AccessTools.Method(typeof(NeowLightRules), nameof(GiftModifiers)));
}
