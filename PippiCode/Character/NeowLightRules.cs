using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Events;
using MegaCrit.Sts2.Core.Runs;

namespace Pippi.PippiCode.Character;

[HarmonyPatch]
internal static class NeowLightRules
{
    private const string ThingsOwner = "Adnermo.STS2_Things";
    private static readonly MethodInfo NativeModifiers =
        AccessTools.PropertyGetter(typeof(IRunState), nameof(IRunState.Modifiers));
    private static readonly MethodInfo Filter =
        AccessTools.DeclaredMethod(typeof(NeowLightRules), nameof(FilterGiftModifiers));

    private static IEnumerable<MethodBase> TargetMethods()
    {
        yield return AccessTools.PropertyGetter(typeof(Neow), "InitialDescription");
        yield return AccessTools.Method(typeof(Neow), "GenerateInitialOptions");
        yield return AccessTools.Method(typeof(Neow), "GenerateNeowModifiers");
    }

    // These are save/lobby configuration, not modifier gifts. Filter the chosen view,
    // not RunState.Modifiers itself, so other readers and multiplayer still see it.
    private static IReadOnlyList<ModifierModel> FilterGiftModifiers(IReadOnlyList<ModifierModel> modifiers) =>
        modifiers.Any(LightMode.IsPippiConfig)
            ? modifiers.Where(m => !LightMode.IsPippiConfig(m)).ToArray()
            : modifiers;

    private static bool CompatibleProvider(CodeInstruction instruction) =>
        instruction.opcode == OpCodes.Call && instruction.operand is MethodInfo method &&
        method.IsStatic && method.ReturnType == NativeModifiers.ReturnType &&
        method.GetParameters() is [{ ParameterType: var runType }] && runType == typeof(IRunState);

    [HarmonyPriority(Priority.Last)]
    [HarmonyAfter(ThingsOwner)]
    private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions,
        MethodBase __originalMethod)
    {
        var code = instructions.ToList();
        var reads = code.Where(op => op.Calls(NativeModifiers)).ToArray();
        // The Things wrapper and other providers with the identical one-input contract
        // can replace the vanilla getter. Preserve their output, not the helper's identity.
        if (reads.Length == 0)
            reads = code.Where(CompatibleProvider).ToArray();
        if (reads.Length != 1)
        {
            MainFile.Logger.Warn($"Light: expected one unambiguous modifier read in Neow.{__originalMethod.Name}; found {reads.Length}.");
            return code;
        }

        return code.SelectMany(op => ReferenceEquals(reads[0], op)
            ? new[] { op, new CodeInstruction(OpCodes.Call, Filter) }
            : new[] { op });
    }
}
