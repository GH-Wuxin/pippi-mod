using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Animation;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Cards;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Vfx;
using MegaCrit.Sts2.Core.ValueProps;

namespace Pippi.PippiCode.Character;

[HarmonyPatch]
internal static class PippiCombatAnimations
{
    private static readonly AsyncLocal<Creature?> CustomBlockOwner = new();

    internal static async Task<decimal> GainBlockWithCustomVisual(Creature creature, int amount,
        CardPlay? cardPlay = null, bool fast = false)
    {
        var prior = CustomBlockOwner.Value;
        CustomBlockOwner.Value = creature;
        try
        {
            return await CreatureCmd.GainBlock(creature, amount, ValueProp.Unpowered, cardPlay, fast);
        }
        finally
        {
            CustomBlockOwner.Value = prior;
        }
    }

    internal static void FlashComboGuard(Creature creature)
    {
        if (creature.GetCreatureNode()?.Body is Node2D body && body.HasMethod("flash_combo_guard"))
            body.Call("flash_combo_guard");
    }

    internal static void FlashComboTempo(Creature creature)
    {
        if (creature.GetCreatureNode()?.Body is Node2D body && body.HasMethod("flash_combo_tempo"))
            body.Call("flash_combo_tempo");
    }

    [HarmonyPatch(typeof(VfxCmd), nameof(VfxCmd.PlayOnCreatureCenter), typeof(Creature), typeof(string), typeof(bool))]
    [HarmonyPrefix]
    private static bool UseNativeBlockVfx(Creature target, string path) =>
        path != "vfx/vfx_block" || CustomBlockOwner.Value != target || target.Player?.Character is not Pippi;

    [HarmonyPatch(typeof(CreatureCmd), nameof(CreatureCmd.GainBlock),
        typeof(Creature), typeof(decimal), typeof(ValueProp), typeof(CardPlay), typeof(bool))]
    private static class SkillBlock
    {
        private static void Prefix(Creature creature, CardPlay? cardPlay, out Creature? __state)
        {
            __state = CustomBlockOwner.Value;
            if (PippiSkillDisplay.ReplacesBlockVfx(creature, cardPlay) || PippiPowerDisplay.ReplacesBlockVfx(creature, cardPlay))
                CustomBlockOwner.Value = creature;
        }

        private static void Finalizer(Creature? __state) => CustomBlockOwner.Value = __state;
    }

    [HarmonyPatch(typeof(NCardTrailVfx), nameof(NCardTrailVfx._Ready))]
    private static class CardTrail
    {
        private const string ScenePath = MainFile.ResPath + "/scenes/vfx/pippi_card_trail.tscn";

        private static void Postfix(NCardTrailVfx __instance, Control ____nodeToFollow)
        {
            bool pippi = ____nodeToFollow switch
            {
                NCard card => card.Model?.Owner?.Character is Pippi,
                NCardFlyShuffleVfx shuffle => shuffle.Get("_trailPath").AsString() == ModelDb.Character<Pippi>().TrailPath,
                _ => false
            };
            if (!pippi || __instance.GetNodeOrNull<Node2D>("Sprites") is not { } sprites ||
                !ResourceLoader.Exists(ScenePath) || GD.Load<PackedScene>(ScenePath) is not { } scene)
                return;

            __instance.GetNodeOrNull<Node2D>("Trails")?.Hide();
            foreach (var child in sprites.GetChildren())
            {
                if (child is CpuParticles2D particles)
                    particles.Emitting = false;
                if (child is CanvasItem visual)
                    visual.Hide();
            }
            sprites.AddChild(scene.Instantiate<Node2D>());
        }
    }

    [HarmonyPatch(typeof(NCreature), nameof(NCreature._Ready))]
    [HarmonyPostfix]
    private static void WatchHealth(NCreature __instance)
    {
        var creature = __instance.Entity;
        if (creature?.Player?.Character is not Pippi ||
            __instance.Visuals?.GetNodeOrNull<Node2D>("%Visuals") is not { } rig || !rig.HasMethod("set_low_health"))
            return;

        void Refresh(int previous, int current)
        {
            // Keep the pose Pippi had before a lethal hit as she drops into her crouch.
            if (creature.CurrentHp > 0)
                rig.Call("set_low_health", creature.GetHpPercentRemaining() <= 0.25);
        }

        creature.CurrentHpChanged += Refresh;
        creature.MaxHpChanged += Refresh;
        __instance.TreeExiting += () =>
        {
            creature.CurrentHpChanged -= Refresh;
            creature.MaxHpChanged -= Refresh;
        };
        Refresh(creature.CurrentHp, creature.CurrentHp);
    }

    [HarmonyPatch(typeof(Hook), nameof(Hook.BeforeCardPlayed))]
    [HarmonyPrefix]
    private static void PlayCardMotion(CardPlay cardPlay)
    {
        PippiSkillDisplay.BeforeChild(cardPlay);
        if (PippiSkillDisplay.Supports(cardPlay) || PippiPowerDisplay.Supports(cardPlay))
            return;
        var motion = cardPlay.Card.Type switch
        {
            CardType.Power => "power",
            CardType.Skill => cardPlay.Card.GainsBlock ? "block" : "cast",
            _ => null
        };

        if (motion != null)
            Play(cardPlay.Player.Creature, motion);
    }

    [HarmonyPatch(typeof(Hook), nameof(Hook.AfterDamageReceived))]
    [HarmonyPrefix]
    private static void PlayBlockedHit(DamageResult result)
    {
        if (result.WasFullyBlocked && result.BlockedDamage > 0)
            Play(result.Receiver, "block");
    }

    [HarmonyPatch(typeof(NCreature), nameof(NCreature.SetAnimationTrigger))]
    [HarmonyPrefix]
    [HarmonyPriority(Priority.First)]
    private static bool KeepCurrentMotion(NCreature __instance, string trigger)
    {
        var creature = __instance.Entity;
        if (creature.Player?.Character is not Pippi)
            return true;

        if (creature.IsDead)
            return trigger is CreatureAnimator.deathTrigger or CreatureAnimator.reviveTrigger;

        if (trigger == CreatureAnimator.attackTrigger && PippiSignatureAttack.IsCasting(__instance.Body))
            return false;

        if ((trigger is CreatureAnimator.castTrigger or "block") && PippiSkillDisplay.Holding(__instance.Body as Node2D))
            return false;
        if ((trigger is CreatureAnimator.castTrigger or CreatureAnimator.powerUpTrigger or "block" or "power") &&
            PippiPowerDisplay.Holding(__instance.Body as Node2D))
            return false;

        var animator = __instance.Body.GetNodeOrNull<AnimationPlayer>("AnimationPlayer");
        if (animator is null)
            return true;

        // A single play can emit several block or hit triggers. Let its main pose appear before restarting it.
        var current = animator.CurrentAnimation.ToString();
        return trigger switch
        {
            CreatureAnimator.castTrigger => current is not ("cast" or "power" or "powerup"),
            CreatureAnimator.powerUpTrigger => current is not ("power" or "powerup"),
            "block" when current == "block" => animator.CurrentAnimationPosition >= 0.56,
            CreatureAnimator.attackTrigger when current == "attack" => animator.CurrentAnimationPosition >= 0.50,
            CreatureAnimator.hitTrigger when current == "hurt" => animator.CurrentAnimationPosition >= 0.36,
            _ => true
        };
    }

    private static void Play(Creature creature, string motion)
    {
        if (creature.Player?.Character is Pippi && !creature.IsDead)
            creature.GetCreatureNode()?.SetAnimationTrigger(motion);
    }

    [HarmonyPatch(typeof(Creature), "GainBlockInternal", typeof(decimal))]
    private static class GainBlock
    {
        private static void Prefix(Creature __instance, out int __state)
        {
            __state = __instance.Block;
        }

        private static void Postfix(Creature __instance, int __state)
        {
            if (__instance.Block <= __state || __instance.Player?.Character is not Pippi || CustomBlockOwner.Value == __instance)
                return;
            var body = __instance.GetCreatureNode()?.Body;
            var animation = body?.GetNodeOrNull<AnimationPlayer>("AnimationPlayer");
            // Passive block can arrive during a hit. Card plays and fully blocked hits have their own triggers.
            if (PippiSignatureAttack.IsCasting(body) || PippiSkillDisplay.Holding(body as Node2D) ||
                PippiPowerDisplay.Holding(body as Node2D) || animation?.CurrentAnimation.ToString() is "attack" or "cast" or "power" or "powerup" or "hurt")
                return;
            Play(__instance, "block");
        }
    }
}
