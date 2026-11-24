using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.CompilerServices;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Nodes.Combat;

namespace Pippi.PippiCode.Difficulty;

// Only the two NHealthBar render methods see the combined amount. The model getter,
// damage pipeline, block loss/gain hooks and native Block pool are never patched here.
internal static class HiddenBlockHud
{
    private static readonly ConditionalWeakTable<Creature, WeakReference<NHealthBar>> Bars = new();
    private static readonly Action<NHealthBar> PaintBlock =
        AccessTools.Method(typeof(NHealthBar), "RefreshBlockUi").CreateDelegate<Action<NHealthBar>>();
    private static readonly Action<NHealthBar> PaintText =
        AccessTools.Method(typeof(NHealthBar), "RefreshText").CreateDelegate<Action<NHealthBar>>();
    private static readonly AccessTools.FieldRef<NHealthBar, Creature> Owner =
        AccessTools.FieldRefAccess<NHealthBar, Creature>("_creature");

    internal static void Refresh(Creature creature)
    {
        if (Bars.TryGetValue(creature, out var handle) && handle.TryGetTarget(out var bar) &&
            GodotObject.IsInstanceValid(bar) && bar.IsNodeReady() && bar.IsInsideTree() && Owner(bar) == creature)
        {
            PaintBlock(bar);
            PaintText(bar);
        }
    }

    [HarmonyPatch(typeof(NHealthBar), "RefreshBlockUi")]
    private static class RememberBar
    {
        private static void Postfix(NHealthBar __instance, Creature ____creature)
        {
            if (____creature?.IsEnemy == true)
                Bars.GetValue(____creature, _ => new WeakReference<NHealthBar>(__instance)).SetTarget(__instance);
        }
    }

    private static int DisplayedBlock(Creature creature) =>
        (int)Math.Min(int.MaxValue, (long)creature.Block + HiddenCombat.VisibleLayer(creature));

    [HarmonyPatch]
    private static class RenderBlock
    {
        private static IEnumerable<MethodBase> TargetMethods()
        {
            yield return AccessTools.Method(typeof(NHealthBar), "RefreshBlockUi");
            yield return AccessTools.Method(typeof(NHealthBar), "RefreshText");
        }

        private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
        {
            var getter = AccessTools.PropertyGetter(typeof(Creature), nameof(Creature.Block));
            var project = AccessTools.Method(typeof(HiddenBlockHud), nameof(DisplayedBlock));
            foreach (var instruction in instructions)
            {
                if (instruction.Calls(getter))
                {
                    instruction.opcode = OpCodes.Call;
                    instruction.operand = project;
                }
                yield return instruction;
            }
        }
    }
}
