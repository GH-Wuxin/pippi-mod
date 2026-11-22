using System.Reflection;
using System.Reflection.Emit;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Animation;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Models.Events;
using MegaCrit.Sts2.Core.Nodes.GodotExtensions;
using MegaCrit.Sts2.Core.Nodes.Vfx;
using MegaCrit.Sts2.Core.Saves;
using MegaCrit.Sts2.Core.Settings;

namespace Pippi.PippiCode.Character;

[HarmonyPatch]
internal static class PippiArchitectAnimations
{
    private static readonly MethodBase PlayerSequence = Sequence("AnimPlayerAttackIfNecessary");
    private static readonly MethodBase CounterSequence = Sequence("AnimArchitectAttackIfNecessary");

    private static MethodBase Sequence(string name) =>
        AccessTools.AsyncMoveNext(AccessTools.DeclaredMethod(typeof(TheArchitect), name));

    private static IEnumerable<MethodBase> TargetMethods() => [PlayerSequence, CounterSequence];

    [HarmonyPatch(typeof(TheArchitect), "WinRun")]
    private static class FinishDialogue
    {
        private static void Prefix(TheArchitect __instance, ref NSpeechBubbleVfx? ____speechBubble)
        {
            if (__instance.Owner is not { Character: Pippi } player || !LocalContext.IsMe(player) || ____speechBubble == null)
                return;

            TaskHelper.RunSafely(____speechBubble.AnimOut());
            ____speechBubble = null;
        }
    }

    // Keep the native hit loop, score split, VFX, speaker and victory transition. Only change its visual beats.
    private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions, MethodBase __originalMethod)
    {
        var encounter = AccessTools.Field(__originalMethod.DeclaringType, "<>4__this");
        var trigger = AccessTools.Method(typeof(CreatureCmd), nameof(CreatureCmd.TriggerAnim));
        var wait = AccessTools.Method(typeof(Cmd), nameof(Cmd.Wait), [typeof(float), typeof(bool)]);
        var impact = AccessTools.Method(typeof(VfxCmd), nameof(VfxCmd.PlayOnCreature));
        bool counter = __originalMethod == CounterSequence;
        foreach (var instruction in instructions)
        {
            if (instruction.Calls(trigger) || (counter && instruction.Calls(wait)))
            {
                var state = new CodeInstruction(OpCodes.Ldarg_0);
                instruction.MoveLabelsTo(state);
                yield return state;
                yield return new CodeInstruction(OpCodes.Ldfld, encounter);
                instruction.operand = AccessTools.Method(typeof(PippiArchitectAnimations),
                    instruction.Calls(trigger) ? nameof(PlaySummitMotion) : nameof(CounterBeat));
            }
            else if (counter && instruction.Calls(impact))
            {
                instruction.operand = AccessTools.Method(typeof(PippiArchitectAnimations), nameof(ShowCounterImpact));
            }
            yield return instruction;
        }
    }

    private static async Task PlaySummitMotion(Creature creature, string trigger, float delay, TheArchitect encounter)
    {
        if (encounter.Owner?.Character is not Pippi || NonInteractiveMode.IsActive)
        {
            await CreatureCmd.TriggerAnim(creature, trigger, delay);
            return;
        }

        bool instant = SaveManager.Instance.PrefsSave.FastMode == FastModeType.Instant;
        if (creature != encounter.Owner.Creature)
        {
            await CreatureCmd.TriggerAnim(creature, trigger, 0);
            if (instant && trigger == CreatureAnimator.hitTrigger)
                await Hold(creature, 0.07f); // Instant skips the vanilla interval between hits.
            return;
        }

        var nativeWindup = CreatureCmd.TriggerAnim(creature, trigger, delay);
        if (creature.GetCreatureNode()?.Body is not { } rig || !rig.HasMethod("wind_up_summit_attack"))
        {
            await nativeWindup;
            return;
        }

        rig.Call("wind_up_summit_attack");
        await nativeWindup;
        if (instant)
            await Hold(creature, 0.045f);
        if (GodotObject.IsInstanceValid(rig) && rig.IsInsideTree())
            rig.Call("land_summit_attack");
    }

    // The native counter has one wait before the lightning and one after it.
    private static Task CounterBeat(float delay, bool ignoreCombatEnd, TheArchitect encounter) =>
        encounter.Owner is { Character: Pippi } player && !NonInteractiveMode.IsActive
            ? Hold(player.Creature, 0.75f)
            : Cmd.Wait(delay, ignoreCombatEnd);

    private static void ShowCounterImpact(Creature target, string path, bool forceIfDead)
    {
        VfxCmd.PlayOnCreature(target, path, forceIfDead);
        if (target.Player?.Character is Pippi && target.IsAlive)
            target.GetCreatureNode()?.SetAnimationTrigger(CreatureAnimator.hitTrigger);
    }

    private static Task Hold(Creature creature, float seconds)
    {
        if (creature.GetCreatureNode() is not { } node || !node.IsInsideTree())
            return Task.CompletedTask;
        var tween = node.CreateTween();
        tween.TweenInterval(seconds);
        return tween.AwaitFinished(node);
    }
}

