using System.Reflection;
using System.Reflection.Emit;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Animation;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Ancients;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Events;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models.Events;
using MegaCrit.Sts2.Core.Nodes.GodotExtensions;
using MegaCrit.Sts2.Core.Nodes.Vfx;
using MegaCrit.Sts2.Core.Saves;
using MegaCrit.Sts2.Core.Settings;
using Pippi.PippiCode.Act4;
using Pippi.PippiCode.Ancients;

namespace Pippi.PippiCode.Character;

[HarmonyPatch]
internal static class PippiArchitectAnimations
{
    private static readonly MethodBase PlayerSequence = Sequence("AnimPlayerAttackIfNecessary");
    private static readonly MethodBase CounterSequence = Sequence("AnimArchitectAttackIfNecessary");

    private static MethodBase Sequence(string name) =>
        AccessTools.AsyncMoveNext(AccessTools.DeclaredMethod(typeof(TheArchitect), name));

    private static IEnumerable<MethodBase> TargetMethods() => [PlayerSequence, CounterSequence];

    [HarmonyPatch(typeof(TheArchitect), "LoadDialogue")]
    private static class ReturnVisits
    {
        private static void Postfix(TheArchitect __instance, ref AncientDialogue? ____dialogue)
        {
            if (__instance.Owner is not { Character: Pippi } player || !LocalContext.IsMe(player) ||
                ____dialogue is not { IsRepeating: true }) return;

            // Keep both introductions and let the native repeat selection occasionally stand.
            List<string> pool = ["original", "page", "challenge", "name", "look", "book"];
            if (player.RunState.Acts.Any(a => a is PippiFourthAct)) pool.Add("escaped");
            if (player.Creature.GetHpPercentRemaining() <= 0.25) pool.Add("rest");
            if (player.RunState.Players.Count > 1) pool.Add("friends");
            if (!LightMode.For(player)) pool.Add("loved");
            string chat = AncientChats.Choose(__instance, pool);
            if (chat == "original") return;

            string cast = chat switch
            {
                "escaped" or "name" => "papa",
                "rest" => "paa",
                _ => "pa"
            };
            var dialogue = new AncientDialogue(Enumerable.Repeat("", cast.Length).ToArray())
            {
                StartAttackers = ArchitectAttackers.None,
                EndAttackers = chat is "look" or "loved" ? ArchitectAttackers.Architect : ArchitectAttackers.Both
            };
            for (int i = 0; i < cast.Length; i++)
            {
                var line = dialogue.Lines[i];
                line.Speaker = cast[i] == 'p' ? AncientDialogueSpeaker.Character : AncientDialogueSpeaker.Ancient;
                line.LineText = new LocString("ancients", $"PIPPI.chat.summit.{chat}.{i}");
                if (i + 1 < cast.Length)
                    line.NextButtonText = new LocString("ancients", cast[i + 1] == 'p' ? "PIPPI.chat.answer" : "PIPPI.chat.next");
            }
            ____dialogue = dialogue;
        }
    }

    [HarmonyPatch(typeof(TheArchitect), "CreateOptionForCurrentLine")]
    private static class StrikeBeforeReply
    {
        private static readonly Func<TheArchitect, ArchitectAttackers, Task<bool>> Strike =
            AccessTools.DeclaredMethod(typeof(TheArchitect), "AnimPlayerAttackIfNecessary")
                .CreateDelegate<Func<TheArchitect, ArchitectAttackers, Task<bool>>>();
        private static readonly Func<TheArchitect, Task> Advance =
            AccessTools.DeclaredMethod(typeof(TheArchitect), "AdvanceDialogue").CreateDelegate<Func<TheArchitect, Task>>();
        private static readonly AccessTools.FieldRef<TheArchitect, NSpeechBubbleVfx?> Bubble =
            AccessTools.FieldRefAccess<TheArchitect, NSpeechBubbleVfx?>("_speechBubble");

        private static bool Prefix(TheArchitect __instance, AncientDialogue ____dialogue, int ____currentLineIndex,
            ref EventOption __result)
        {
            if (____currentLineIndex != 0 || __instance.Owner?.Character is not Pippi ||
                ____dialogue.Lines[0].LineText?.LocEntryKey is not ("PIPPI.chat.summit.look.0" or "PIPPI.chat.summit.loved.0"))
                return true;

            // Use the normal Continue click for the player's attack. WinRun still owns the counter and victory.
            __result = new EventOption(__instance, () => StrikeThenAdvance(__instance),
                ____dialogue.Lines[0].NextButtonText!, new LocString("events", "PIPPI_ACT4_EMPTY"),
                __instance.Id.Entry + ".dialogue.0", []).ThatWontSaveToChoiceHistory();
            return false;
        }

        private static async Task StrikeThenAdvance(TheArchitect encounter)
        {
            if (Bubble(encounter) is { } bubble)
            {
                Bubble(encounter) = null;
                _ = TaskHelper.RunSafely(bubble.AnimOut());
            }
            await Strike(encounter, ArchitectAttackers.Player);
            await Advance(encounter);
        }
    }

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

