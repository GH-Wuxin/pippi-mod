using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Monsters;
using Pippi.PippiCode.Powers;

namespace Pippi.PippiCode.Difficulty;

internal static class PippiChallengeIndicators
{
    private static void Add<T>(Creature creature) where T : PippiChallengeIndicatorPower
    {
        if (creature.HasPower<T>())
            return;

        // Use the native UI notification without running PowerCmd application hooks.
        // These informational powers cannot spend an Artifact, trigger another model's
        // reaction to gaining a power, or become subject to amount modifiers.
        ModelDb.Power<T>().ToMutable().ApplyInternal(creature, 1, silent: true);
    }

    private static void AddPlayerIndicator(Creature creature)
    {
        if (creature.Player is { } player && PippiChallengeModes.Hidden(player.RunState))
            Add<HiddenChallengePower>(creature);
    }

    private static void AddEnemyIndicator(Creature creature)
    {
        if (!creature.IsEnemy || !creature.IsAlive || creature.CombatState is not { } combat)
            return;

        if (PippiChallengeModes.Hidden(combat.RunState) && !HiddenCombat.IsExempt(creature) &&
            !Act4.BanchoCombat.Suppresses(combat, Act4.BanchoMod.Hd))
        {
            Add<HiddenEnemyChallengePower>(creature);
        }

        // Display the chosen run rule; actual bonus actions still use the audited pool.
        if (!PippiTempoCombat.IndicatorsAvailable)
            return;
        if (PippiChallengeModes.Nightcore(combat.RunState))
            Add<NightcoreChallengePower>(creature);
        else if (PippiChallengeModes.DoubleTime(combat.RunState) &&
                 !Act4.BanchoCombat.Suppresses(combat, Act4.BanchoMod.Dt))
            Add<DoubleTimeChallengePower>(creature);
    }

    [HarmonyPatch(typeof(Hook), nameof(Hook.BeforeCombatStart))]
    private static class AtCombatStart
    {
        [HarmonyPriority(Priority.Last)]
        private static void Postfix(ICombatState combatState, ref Task __result) =>
            __result = AfterStart(__result, combatState);

        private static async Task AfterStart(Task native, ICombatState combatState)
        {
            await native;
            foreach (var player in combatState.Players)
                AddPlayerIndicator(player.Creature);
            foreach (var enemy in combatState.Enemies.ToArray())
                AddEnemyIndicator(enemy);
        }
    }

    [HarmonyPatch(typeof(Creature), nameof(Creature.AfterAddedToRoom))]
    private static class ForSummonedEnemy
    {
        private static void Postfix(Creature __instance, ref Task __result)
        {
            if (__instance.IsEnemy && __instance.CombatState is { } combat &&
                (PippiChallengeModes.Hidden(combat.RunState) || PippiChallengeModes.Nightcore(combat.RunState) ||
                 PippiChallengeModes.DoubleTime(combat.RunState)))
                __result = AfterAdded(__result, __instance);
        }

        private static async Task AfterAdded(Task native, Creature creature)
        {
            await native;
            AddEnemyIndicator(creature);
        }
    }

    [HarmonyPatch(typeof(TestSubject), "RespawnMove")]
    private static class AfterTestSubjectRespawn
    {
        private static void Prefix(TestSubject __instance) => HiddenCombat.InvalidateLayer(__instance.Creature);

        private static void Postfix(TestSubject __instance, ref Task __result) =>
            __result = RefreshRestoredEnemy(__result, __instance);

        private static async Task RefreshRestoredEnemy(Task native, TestSubject monster)
        {
            await native;
            // The indicator powers opt out of death cleanup. Recheck after the
            // two complete revives without switching or stacking its persistent marker.
            AddEnemyIndicator(monster.Creature);
        }
    }
}
