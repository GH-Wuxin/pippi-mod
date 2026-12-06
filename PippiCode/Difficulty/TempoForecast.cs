using HarmonyLib;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Monsters;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using Pippi.PippiCode.Act4;
using Pippi.PippiCode.Monsters;
using Pippi.PippiCode.Powers;

namespace Pippi.PippiCode.Difficulty;

// A presentation-only copy. Never write projected numbers back to the AI state
// (the same move can be selected for both actions).
internal static class TempoForecast
{
    private static readonly Action<AttackIntent, Func<decimal>> SetDamage =
        AccessTools.PropertySetter(typeof(AttackIntent), nameof(AttackIntent.DamageCalc))
            .CreateDelegate<Action<AttackIntent, Func<decimal>>>();

    internal static MultiAttackIntent Counted(Func<decimal> damage, Func<int> hits)
    {
        var intent = new MultiAttackIntent(0, hits);
        SetDamage(intent, damage);
        return intent;
    }

    internal static AbstractIntent Next(Creature actor, MoveState first, MoveState next, AbstractIntent intent)
    {
        if (intent is not AttackIntent { DamageCalc: { } damage } attack) return intent;
        if (actor.Monster is RhythmMonster)
        {
            // Vigor is spent by the main attack. Strength and roll length
            // gained by that move affect the bonus before the next AI roll.
            var hive=actor.Monster as HiveActor;
            decimal AfterMain()=>damage()-actor.GetPowerAmount<VigorPower>()+
                (actor.Monster switch {
                    HiveActor h=>h.GainAfter(first.Id),
                    RhythmMonster m=>m.GainBeforeBonus(first.Id),
                    _=>0 });
            if (actor.Monster is GhostCursor cursor && first.Id=="FINALE_MOVE") return cursor.EchoForecast();
            if(attack is MultiAttackIntent multi)
                return Counted(AfterMain,()=>hive?.BonusHits(first.Id,multi.Repeats)??multi.Repeats);
            return new SingleAttackIntent(AfterMain);
        }
        if (!PippiChallengeModes.Whitecar(actor.CombatState?.RunState)) return intent;
        decimal Forecast() => Project(actor, first, next.Id, damage());
        if (attack is SingleAttackIntent) return new SingleAttackIntent(Forecast);
        if (attack is MultiAttackIntent)
        {
            var copy = new MultiAttackIntent(0, () => attack.Repeats);
            SetDamage(copy, Forecast);
            return copy;
        }
        return intent;
    }

    private static decimal Project(Creature c, MoveState move, string next, decimal damage)
    {
        var m = c.Monster!;
        if (m.IsPerformingMove || c.CombatState is not { } state) return damage;
        int Stat(string key) => (int)AccessTools.PropertyGetter(m.GetType(), key).Invoke(m, null)!;
        int vigor = c.GetPowerAmount<VigorPower>();
        int strength = c.GetPowerAmount<StrengthPower>() - c.GetPowerAmount<OopartPower>();
        int delta = move.Intents.Any(i => i is AttackIntent) ? -vigor : 0;
        delta += (m, move.Id) switch
        {
            (RedDrumBeast red, DrumRules.BigDon) => red.Gain,
            (FuzzyWurmCrawler, "INHALE") => WhitecarRules.Inhale,
            (Nibbit, "HISS_MOVE") => Stat("HissStrengthGain"),
            (CubexConstruct, "CHARGE_UP_MOVE" or "REPEATER_BLAST_MOVE" or "REPEATER_BLAST_MOVE_2") => WhitecarRules.Repeater,
            (BruteRubyRaider, "ROAR_MOVE") => 3,
            (SnappingJaxfruit, "ENERGY_ORB_MOVE") => 4,
            (Wriggler, "WRIGGLE_MOVE") => 4,
            (KinPriest, "RITUAL_MOVE") => Stat("RitualStrength"),
            (KinFollower, "POWER_DANCE_MOVE") => Stat("DanceStrength"),
            (Vantom, "PREPARE_MOVE") => Stat("PrepareStrength"),
            (Seapunk, "BUBBLE_BURP_MOVE") => Stat("BubbleStr"),
            (SludgeSpinner, "RAGE_MOVE") => 6,
            (GremlinMerc, "HEHE_MOVE") => 2,
            (SewerClam, "PRESSURIZE_MOVE") => 8,
            (PhantasmalGardener, "ENLARGE_MOVE") => Stat("EnlargeStr"),
            (SkulkingColony, "INERTIA_MOVE") => Stat("InertiaStrengthGain"),
            (TerrorEel, "THRASH_MOVE") => 12,
            (LagavulinMatriarch, "SOUL_SIPHON_MOVE") => 2,
            (BowlbugNectar, "BUFF_MOVE") => Stat("BuffStrengthGain"),
            (Exoskeleton, "ENRAGE_MOVE") => 5,
            (LouseProgenitor, "CURL_AND_GROW_MOVE") => Stat("GrowStrength"),
            (Myte, "SUCK_MOVE") => Stat("SuckStrength"),
            (SlumberingBeetle, "ROLL_OUT_MOVE") => 5,
            (TheObscura, "SAIL_MOVE") => 6,
            (DecimillipedeSegment, "BULK_MOVE") => 2,
            (TheInsatiable, "SALIVATE_MOVE") => Stat("SalivateStrength"),
            (ScrollOfBiting, "MORE_TEETH") => 4,
            (TurretOperator, "RELOAD_MOVE") => 2,
            (LivingShield, "SMASH_MOVE") => Stat("EnrageStr"),
            (FrogKnight, "FOR_THE_QUEEN") => 10,
            (GlobeHead, "GALVANIC_BURST") => 2,
            (SlimedBerserker, "LEECHING_HUG_MOVE") => 6,
            (TheLost, "DEBILITATING_SMOG") => 3,
            (TheForgotten, "MIASMA") when next == "DREAD" => 3,
            (FlailKnight, "WAR_CHANT") => 6,
            (MechaKnight, "WINDUP_MOVE") => 8,
            (Queen, "ENRAGE_MOVE") => 2,
            (TestSubject, "BURNING_GROWL_MOVE") => Stat("BurningGrowlStrengthGain"),
            (FakeMerchantMonster, "ENRAGE_MOVE") => 2,
            (Ppy, "CALIBRATE") => BanchoCombat.HasKick(state) ? Ppy.CalibrateStrength / 2 : Ppy.CalibrateStrength,
            (Ppy, "CLEAR_WARMUP" or "RANK_CLEANSE") =>
                c.GetPowerAmount<OopartPower>() + Math.Max(0, -c.GetPowerAmount<StrengthPower>()),
            _ => 0
        };

        // Native GetSingleDamage applies the current additive bonuses, multipliers
        // and caps after DamageCalc. Account for a newly applied Vulnerable here.
        var target = LocalContext.GetMe(state)?.Creature;
        bool vulnerable = target != null && !target.HasPower<VulnerablePower>() && (m, move.Id) switch
        {
            (Ppy, "RANK_STREAM") => true,
            // Six pairs of stat losses and Weak all resolve before Vulnerable.
            (Ppy, "CALIBRATE") => target.GetPowerAmount<ArtifactPower>() < Ppy.StatDrains * 2 + 2,
            (Ppy, "RANK_CLEANSE") => c.HasPower<VulnerablePower>() &&
                target.GetPowerAmount<ArtifactPower>() <= (c.HasPower<WeakPower>() ? 1 : 0),
            (Mawler, "ROAR_MOVE") or (Flyconid, "VULNERABLE_SPORES_MOVE") or (SoulFysh, "SCREAM_MOVE")
                or (SoulNexus, "DRAIN_LIFE_MOVE") or (InfestedPrism, "PULSATE_MOVE") or (OwlMagistrate, "VERDICT")
                or (Ovicopter, "TENDERIZER_MOVE") or (TestSubject, "SKULL_BASH_MOVE") => !target.HasPower<ArtifactPower>(),
            _ => false
        };
        decimal projected = damage + delta;
        if (m is Ppy && move.Id is "CLEAR_WARMUP" or "RANK_CLEANSE" && c.GetPower<WeakPower>() is { } weak)
        {
            decimal factor = weak.ModifyDamageMultiplicative(target, projected, MegaCrit.Sts2.Core.ValueProps.ValueProp.Move, c, null, null);
            if (factor > 0) projected = (projected + strength + vigor) / factor - strength - vigor;
        }
        if (vulnerable) projected += (projected + strength + vigor) * .5m;
        return projected;
    }
}
