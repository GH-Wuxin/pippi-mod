using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.CompilerServices;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.ValueProps;

namespace Pippi.PippiCode.Difficulty;

// Use the same total for the health bar and the native hit's block-break checks.
// Reads of Creature.Block elsewhere still refer to ordinary Block.
internal static class HiddenBlockHud
{
    private static readonly ConditionalWeakTable<Creature, WeakReference<NHealthBar>> Bars = new();
    private static readonly Action<NHealthBar> PaintBlock =
        AccessTools.Method(typeof(NHealthBar), "RefreshBlockUi").CreateDelegate<Action<NHealthBar>>();
    private static readonly Action<NHealthBar> PaintText =
        AccessTools.Method(typeof(NHealthBar), "RefreshText").CreateDelegate<Action<NHealthBar>>();
    private static readonly AccessTools.FieldRef<NHealthBar, Creature> Owner =
        AccessTools.FieldRefAccess<NHealthBar, Creature>("_creature");

    internal static NHealthBar? BarFor(Creature creature) =>
        Bars.TryGetValue(creature, out var handle) && handle.TryGetTarget(out var bar) &&
        GodotObject.IsInstanceValid(bar) && bar.IsNodeReady() && bar.IsInsideTree() && Owner(bar) == creature
            ? bar : null;

    internal static void Refresh(Creature creature)
    {
        if (BarFor(creature) is { } bar)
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

    [HarmonyPatch(typeof(NHealthBar), "RefreshText")]
    private static class ReadyLock
    {
        private static void Postfix(NHealthBar __instance, Creature ____creature)
        {
            if (____creature?.Monster is not Act4.Ppy { LightBoss: false } boss) return;
            var mark = __instance.GetNodeOrNull<TextureRect>("PippiReadyLock");
            bool show = !boss.PhaseActed && !boss.Rising && ____creature.IsAlive &&
                ____creature.CurrentHp <= boss.ReadyFloor && !(boss.Whitecar && FlashlightDisplay.MaskIntent(____creature));
            if (show && mark == null)
            {
                mark = new TextureRect
                {
                    Name = "PippiReadyLock", Texture = GD.Load<Texture2D>("res://images/ui/top_panel/reminder_lock.png"),
                    ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                    StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
                    MouseFilter = Control.MouseFilterEnum.Ignore,
                    AnchorLeft = 1, AnchorRight = 1, AnchorTop = .5f, AnchorBottom = .5f,
                    OffsetLeft = 4, OffsetRight = 30, OffsetTop = -13, OffsetBottom = 13
                };
                __instance.AddChild(mark);
            }
            if (mark != null) mark.Visible = show;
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
            // Native 0.115 uses the same calculation for damage previews and committed hits.
            const BindingFlags flags = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Static;
            if (typeof(CreatureCmd).GetMethod("GetDamageResults", flags,
                [typeof(IRunState), typeof(ICombatState), typeof(Creature), typeof(decimal),
                 typeof(ValueProp), typeof(Creature), typeof(CardModel), typeof(DamagePreviewTiming)]) is { } calculate)
                yield return calculate;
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
