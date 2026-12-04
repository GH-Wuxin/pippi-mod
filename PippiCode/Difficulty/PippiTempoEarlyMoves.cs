using System.Reflection;
using HarmonyLib;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Monsters;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using MegaCrit.Sts2.Core.ValueProps;

namespace Pippi.PippiCode.Difficulty;

/// <summary>
/// Explicit early-encounter adapters. These are original native handlers, paired
/// with their original state intents, but never advance the monster's AI graph.
/// Sources: v0.113.0 handler review, v0.113.1-beta extracted attack-pattern IDs.
/// </summary>
internal static class PippiTempoEarlyMoves
{
    internal static void Register()
    {
        // Independent attacks/actions: no spawn, phase, timer, or persistent pose mutation.
        PippiTempoCombat.RegisterNativePool<AssassinRubyRaider>("KILLSHOT_MOVE");
        PippiTempoCombat.RegisterNativePool<BruteRubyRaider>(false, "BEAT_MOVE", "ROAR_MOVE");
        PippiTempoCombat.RegisterNativePool<EyeWithTeeth>("DISTRACT_MOVE");
        PippiTempoCombat.RegisterNativePool<Guardbot>("GUARD_MOVE");
        PippiTempoCombat.RegisterNativePool<Seapunk>(false, "SEA_KICK_MOVE", "SPINNING_KICK_MOVE", "BUBBLE_BURP_MOVE");
        PippiTempoCombat.RegisterNativePool<SlitheringStrangler>(false, "CONSTRICT", "THWACK", "LASH");
        PippiTempoCombat.RegisterNativePool<SnappingJaxfruit>("ENERGY_ORB_MOVE");
        PippiTempoCombat.RegisterNativePool<Stabbot>("STAB_MOVE");
        PippiTempoCombat.RegisterNativePool<TwigSlimeS>("TACKLE_MOVE");
        PippiTempoCombat.RegisterNativePool<Zapbot>("ZAP");

        // These two SWING states share one handler; don't weight one attack twice.
        PippiTempoCombat.RegisterAdapter<AxeRubyRaider>(static (_, native, candidate) => Bind(candidate, native.Id switch
        {
            "SWING_1" or "SWING_2" => candidate.Id == "BIG_SWING",
            "BIG_SWING" => candidate.Id == "SWING_1",
            _ => false
        }));

        // The Effigy's wake-up changes music and adds 10 Strength. Only supplement its awake cycle.
        PippiTempoCombat.RegisterNativePool<BygoneEffigy>("SLASHES_MOVE");
        // Ritual is an opening setup only, never a second ritual or a later option.
        PippiTempoCombat.RegisterAdapter<CalcifiedCultist>(static (_, native, candidate) => Bind(candidate,
            (native.Id is "INCANTATION_MOVE" or "DARK_STRIKE_MOVE") && candidate.Id == "DARK_STRIKE_MOVE"));

        // The opening branch cannot choose Vulnerable Spores. Subsequent turns can.
        PippiTempoCombat.RegisterAdapter<Flyconid>(static (monster, native, candidate) => Bind(candidate,
            (native.Id is "FRAIL_SPORES_MOVE" or "VULNERABLE_SPORES_MOVE" or "SMASH_MOVE") &&
            candidate.Id != native.Id && (candidate.Id switch
            {
                "FRAIL_SPORES_MOVE" or "SMASH_MOVE" => true,
                "VULNERABLE_SPORES_MOVE" => monster.Creature.CombatState?.RoundNumber > 1,
                _ => false
            })));

        // The summon is one scripted opening. SWIPE_MOVE and SWIPE_RANDOM_MOVE are the
        // same attack; use one representative rather than weighting duplicate handlers.
        PippiTempoCombat.RegisterAdapter<Fogmog>(static (_, native, candidate) => Bind(candidate, native.Id switch
        {
            "ILLUSION_MOVE" or "HEADBUTT_MOVE" => candidate.Id == "SWIPE_MOVE",
            "SWIPE_MOVE" or "SWIPE_RANDOM_MOVE" => candidate.Id == "HEADBUTT_MOVE",
            _ => false
        }));

        PippiTempoCombat.RegisterAdapter<FossilStalker>(static (_, native, candidate) => Bind(candidate,
            (native.Id is "TACKLE_MOVE" or "LATCH_MOVE" or "LASH_MOVE") &&
            (candidate.Id is "TACKLE_MOVE" or "LATCH_MOVE" or "LASH_MOVE") && candidate.Id != native.Id));

        // Haunted Ship's Dazed/Weak opener does not recur in its native loop.
        PippiTempoCombat.RegisterAdapter<HauntedShip>(static (_, native, candidate) => Bind(candidate, native.Id switch
        {
            "HAUNT_MOVE" or "STOMP_MOVE" => candidate.Id == "SWIPE_MOVE",
            "SWIPE_MOVE" => candidate.Id == "STOMP_MOVE",
            _ => false
        }));

        // Cover both visible Inklet attack branches; the heavy moves only follow Jab.
        PippiTempoCombat.RegisterAdapter<Inklet>(static (_, native, candidate) => Bind(candidate, native.Id switch
        {
            "JAB_MOVE" => candidate.Id is "WHIRLWIND_MOVE" or "PIERCING_GAZE_MOVE",
            "WHIRLWIND_MOVE" or "PIERCING_GAZE_MOVE" => candidate.Id == "JAB_MOVE",
            _ => false
        }));

        // Don't spread opening Smoggy again or copy Bloat's Gas Bomb summons.
        PippiTempoCombat.RegisterAdapter<LivingFog>(static (_, native, candidate) => Bind(candidate,
            (native.Id is "BLOAT_MOVE" or "SUPER_GAS_BLAST_MOVE") && candidate.Id == "SUPER_GAS_BLAST_MOVE"));

        // These attacks reuse the CURRENT visual scale; only native Enlarge increases it.
        PippiTempoCombat.RegisterAdapter<PhantasmalGardener>(static (_, native, candidate) => Bind(candidate,
            (native.Id is "BITE_MOVE" or "LASH_MOVE" or "FLAIL_MOVE" or "ENLARGE_MOVE") &&
            (candidate.Id is "BITE_MOVE" or "LASH_MOVE" or "FLAIL_MOVE") && candidate.Id != native.Id));

        // The native sleep/spawn states are never included or advanced.
        PippiTempoCombat.RegisterNativePool<SneakyGremlin>("TACKLE_MOVE");

        // Whirl animates correctly in both thorn poses without adding/removing Thorn stacks.
        PippiTempoCombat.RegisterAdapter<Toadpole>(static (_, native, candidate) => Bind(candidate,
            (native.Id is "SPIKE_SPIT_MOVE" or "WHIRL_MOVE" or "SPIKEN_MOVE") && candidate.Id == "WHIRL_MOVE"));

        PippiTempoCombat.RegisterAdapter<TrackerRubyRaider>(static (_, native, candidate) => Bind(candidate,
            (native.Id is "TRACK_MOVE" or "HOUNDS_MOVE") && candidate.Id == "HOUNDS_MOVE"));

        // Sticky Shot cannot repeat immediately; the two handlers have no lasting phase data.
        PippiTempoCombat.RegisterAdapter<TwigSlimeM>(static (_, native, candidate) => Bind(candidate, native.Id switch
        {
            "POKEY_POUNCE_MOVE" => candidate.Id == "STICKY_SHOT_MOVE",
            "STICKY_SHOT_MOVE" => candidate.Id == "POKEY_POUNCE_MOVE",
            _ => false
        }));

        RegisterCrossbow();
        RegisterGremlin();
        RegisterRat();
    }

    private static void RegisterCrossbow()
    {
        var fireDamage = AccessTools.DeclaredPropertyGetter(typeof(CrossbowRubyRaider), "FireDamage");
        if (fireDamage?.ReturnType != typeof(int))
            return;
        var getFireDamage = fireDamage.CreateDelegate<Func<CrossbowRubyRaider, int>>();
        PippiTempoCombat.RegisterAdapter<CrossbowRubyRaider>((monster, native, candidate) =>
        {
            // Keep the actual crossbow in the state set by the one scheduled action.
            // Reload's block and Fire's shot are real effects; the bonus does not replay
            // the animator triggers which carry the loaded/unloaded pose between turns.
            if (native.Id == "FIRE_MOVE" && candidate.Id == "RELOAD_MOVE")
                return new(candidate.Intents, async _ =>
                {
                    await CreatureCmd.GainBlock(monster.Creature, WhitecarRules.Reload, ValueProp.Move, null);
                });
            if (native.Id == "RELOAD_MOVE" && candidate.Id == "FIRE_MOVE")
                return new(candidate.Intents, async _ =>
                {
                    await DamageCmd.Attack(getFireDamage(monster)).FromMonster(monster).WithNoAttackerAnim()
                        .WithAttackerFx(null, "event:/sfx/enemy/enemy_attacks/crossbow_ruby_raider/crossbow_ruby_raider_attack")
                        .WithHitFx("vfx/vfx_attack_slash").Execute(null);
                });
            return null;
        });
    }

    private static void RegisterGremlin()
    {
        if (!GremlinBonusSteal.Available)
            return;
        PippiTempoCombat.RegisterAdapter<GremlinMerc>((monster, native, candidate) =>
            (native.Id is "GIMME_MOVE" or "DOUBLE_SMASH_MOVE" or "HEHE_MOVE") &&
            (candidate.Id is "DOUBLE_SMASH_MOVE" or "HEHE_MOVE") && native.Id != candidate.Id &&
            PippiTempoCombat.NativeAction(candidate) is { } action
                ? new(candidate.Intents, targets => GremlinBonusSteal.Play(monster, action, targets))
                : null);
    }

    [HarmonyPatch]
    private static class GremlinBonusSteal
    {
        private static readonly MethodInfo? Steal = AccessTools.DeclaredMethod(typeof(GremlinMerc), "Steal", Type.EmptyTypes);
        private static readonly AsyncLocal<GremlinMerc?> Actor = new();
        internal static bool Available => Steal?.ReturnType == typeof(Task);

        private static bool Prepare() => Available;
        private static MethodBase? TargetMethod() => Steal;
        private static bool Prefix(GremlinMerc __instance, ref Task __result)
        {
            if (!ReferenceEquals(Actor.Value, __instance))
                return true;
            // Gremlin's attack, animation and Weak/Strength stay native. The bonus
            // does not tax the player's gold a second time in the same action.
            __result = Task.CompletedTask;
            return false;
        }

        internal static async Task Play(GremlinMerc monster, Func<IReadOnlyList<Creature>, Task> action,
            IReadOnlyList<Creature> targets)
        {
            var previous = Actor.Value;
            Actor.Value = monster;
            try { await action(targets); }
            finally { Actor.Value = previous; }
        }
    }

    private static void RegisterRat()
    {
        var summonClock = AccessTools.DeclaredField(typeof(TwoTailedRat), "_turnsUntilSummonable");
        if (summonClock?.FieldType != typeof(int))
            return;
        PippiTempoCombat.RegisterAdapter<TwoTailedRat>((monster, native, candidate) =>
        {
            if (native.Id is not ("SCRATCH_MOVE" or "DISEASE_BITE_MOVE" or "SCREECH_MOVE" or "CALL_FOR_BACKUP_MOVE") ||
                candidate.Id is not ("SCRATCH_MOVE" or "DISEASE_BITE_MOVE" or "SCREECH_MOVE") ||
                native.Id == candidate.Id || PippiTempoCombat.NativeAction(candidate) is not { } action)
                return null;
            return new(candidate.Intents, async targets =>
            {
                int before = (int)summonClock.GetValue(monster)!;
                Task continuation;
                try { continuation = action(targets); }
                finally
                {
                    // All three audited handlers subtract one at entry, before their first
                    // await. The normal enemy turn remains the sole tick on this clock.
                    if ((int)summonClock.GetValue(monster)! == before - 1)
                        summonClock.SetValue(monster, before);
                }
                await continuation;
            });
        });
    }

    private static PippiTempoCombat.AdaptedMove? Bind(MoveState candidate, bool allowed) =>
        allowed && PippiTempoCombat.NativeAction(candidate) is { } action
            ? new PippiTempoCombat.AdaptedMove(candidate.Intents, action)
            : null;
}
