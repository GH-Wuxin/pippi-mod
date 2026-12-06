using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Saves;
using MegaCrit.Sts2.Core.Settings;
using Pippi.PippiCode.Character;

namespace Pippi.PippiCode.Monsters;

// Keep combat decisions entirely in the model. Views may be absent in tests,
// destroyed during retaliation, or replaced by a bestiary preview.
internal static class PaintedMonsterView
{
    private static Node2D? Stage(NCreature? node) =>
        node?.Visuals?.GetNodeOrNull<Node2D>("%Visuals");

    [HarmonyPatch(typeof(NCreature), nameof(NCreature._Ready))]
    private static class Setup
    {
        private static void Postfix(NCreature __instance)
        {
            if (__instance.Entity.Monster is ApproachBug bug && Stage(__instance) is { } stage)
                stage.Call("setup", bug.Second ? 2 : 1, BeatmapSfxBus.GetOrCreate());
            else if (__instance.Entity.Monster is DrumBeast && Stage(__instance) is { } drum)
                drum.Call("setup", BeatmapSfxBus.GetOrCreate());
            else if (__instance.Entity.Monster is RhythmMonster monster && Stage(__instance) is { } body)
            {
                body.Call("setup", BeatmapSfxBus.GetOrCreate());
                monster.Sync(body);
            }
        }
    }

    [HarmonyPatch(typeof(NCreature), nameof(NCreature.SetAnimationTrigger))]
    private static class Reaction
    {
        private static void Postfix(NCreature __instance, string __0)
        {
            if (__0 == "Hit" && __instance.Entity.Monster is ApproachBug or DrumBeast or RhythmMonster)
                Stage(__instance)?.Call("hurt");
        }
    }

    // Non-Spine actors don't get a native Dead trigger. Let the normal death
    // task own the health bar, intents and removal while the shell tips over.
    [HarmonyPatch(typeof(NCreature), nameof(NCreature.StartDeathAnim))]
    private static class Fall
    {
        private static void Prefix(NCreature __instance)
        {
            // Instant mode removes the creature in this frame. Start the
            // goodbye immediately and let the audio finish independently.
            if (__instance.Entity.Monster is MainMenuBoss)
                Stage(__instance)?.Call("fall",SaveManager.Instance.PrefsSave.FastMode==FastModeType.Instant);
            else if (__instance.Entity.Monster is ApproachBug or DrumBeast or RhythmMonster)
                Stage(__instance)?.Call("fall");
            if (__instance.Entity.Monster is SliderLouse or WhistleBird && __instance.Entity.CombatState is { } combat)
                foreach (var other in combat.Enemies.Where(c => c.IsAlive).Select(c => c.Monster).OfType<RhythmMonster>())
                    _ = other.Refresh();
        }
    }

    [HarmonyPatch(typeof(NCreature), nameof(NCreature.UpdateIntent))]
    private static class ArtState
    {
        private static void Postfix(NCreature __instance)
        {
            if (__instance.Entity.Monster is RhythmMonster m) m.Sync(Stage(__instance));
        }
    }

    internal static async Task<Motion> WindUp(MonsterModel monster, string name, IReadOnlyList<Creature> targets, int beat=1, int count=1)
    {
        if (Stage(monster.Creature.GetCreatureNode()) is not { } stage || !stage.IsInsideTree() ||
            !stage.HasMethod("begin_move")) return default;
        var points = targets.Select(t => t.GetCreatureNode()).OfType<NCreature>()
            .Select(n => stage.ToLocal(n.VfxSpawnPosition)).ToArray();
        var run = RunManager.Instance.DebugOnlyGetState();
        bool fast = run != null && FastPresentation.Enabled(run);
        if (stage.HasMethod("sequence")) stage.Call("sequence",beat,count,name);
        long ticket = stage.Call("begin_move", name, points, fast).AsInt64();
        var motion = new Motion(stage, ticket);
        await motion.Wait("winding_up");
        return motion;
    }

    internal readonly record struct Motion(Node2D? Stage, long Ticket)
    {
        internal async Task Wait(string predicate)
        {
            if (Stage is not { } node || !GodotObject.IsInstanceValid(node) || !node.IsInsideTree()) return;
            var tree = node.GetTree();
            // A disabled or paused presentation must never strand a monster turn.
            ulong deadline = Time.GetTicksMsec() + 1800;
            while (GodotObject.IsInstanceValid(node) && node.IsInsideTree() &&
                   Time.GetTicksMsec() < deadline && node.Call(predicate, Ticket).AsBool())
                await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
        }

        internal void Contact()
        {
            if (Stage is { } node && GodotObject.IsInstanceValid(node) && node.IsInsideTree())
                node.Call("contact", Ticket);
        }

        internal void EndSequence()
        {
            if(Stage is {} node && GodotObject.IsInstanceValid(node) && node.IsInsideTree() && node.HasMethod("end_sequence"))
                node.Call("end_sequence",Ticket);
        }

        internal Task Recover() => Wait("recovering");
    }
}
