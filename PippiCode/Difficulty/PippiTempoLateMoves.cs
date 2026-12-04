using HarmonyLib;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models.Cards;
using MegaCrit.Sts2.Core.Models.Monsters;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using MegaCrit.Sts2.Core.Nodes.Vfx;

namespace Pippi.PippiCode.Difficulty;

/// <summary>Native move pools audited against the Act II/III encounter loops.</summary>
internal static class PippiTempoLateMoves
{
    internal static void Register()
    {
        PippiTempoCombat.RegisterNativePool<BowlbugSilk>("THRASH_MOVE", "TOXIC_SPIT_MOVE");
        PippiTempoCombat.RegisterNativePool<FlailKnight>(false, "WAR_CHANT", "FLAIL_MOVE", "RAM_MOVE");
        PippiTempoCombat.RegisterNativePool<InfestedPrism>("JAB_MOVE", "JAB_MOVE_2", "WHIRLWIND_MOVE", "PULSATE_MOVE");
        PippiTempoCombat.RegisterNativePool<Myte>("TOXIC_MOVE", "BITE_MOVE", "SUCK_MOVE");
        PippiTempoCombat.RegisterNativePool<Parafright>("SLAM_MOVE");
        PippiTempoCombat.RegisterNativePool<PunchConstruct>("READY_MOVE", "STRONG_PUNCH_MOVE", "FAST_PUNCH_MOVE");
        PippiTempoCombat.RegisterNativePool<SlumberingBeetle>("ROLL_OUT_MOVE");
        PippiTempoCombat.RegisterNativePool<TheForgotten>("MIASMA", "DREAD");
        PippiTempoCombat.RegisterNativePool<TurretOperator>("UNLOAD_MOVE", "UNLOAD_MOVE_2", "RELOAD_MOVE");
        // The original Noise move adds one Dazed to discard and one at a random
        // draw-pile position. Native insertion RNG runs on execution, not preview.
        PippiTempoCombat.RegisterNativePool<Noisebot>("NOISE_MOVE");

        // Exoskeleton enrages in a distinct branch after Mandibles, not as a random attack.
        PippiTempoCombat.RegisterAdapter<Exoskeleton>((_, native, candidate) => BindWhen(
            native.Id is "SKITTER_MOVE" or "MANDIBLES_MOVE" or "ENRAGE_MOVE" &&
            candidate.Id is "SKITTER_MOVE" or "MANDIBLES_MOVE" &&
            native.Id != candidate.Id, candidate));

        // Transition moves can be scheduling anchors, but are never bonus candidates.
        PippiTempoCombat.RegisterAdapter<FrogKnight>((_, native, candidate) => BindWhen(
            native.Id is "FOR_THE_QUEEN" or "STRIKE_DOWN_EVIL" or "TONGUE_LASH" or "BEETLE_CHARGE" &&
            candidate.Id is "STRIKE_DOWN_EVIL" or "TONGUE_LASH", candidate));
        PippiTempoCombat.RegisterAdapter<TheObscura>((_, native, candidate) => BindWhen(
            native.Id is "ILLUSION_MOVE" or "PIERCING_GAZE_MOVE" or "SAIL_MOVE" or "HARDENING_STRIKE_MOVE" &&
            candidate.Id is "PIERCING_GAZE_MOVE" or "SAIL_MOVE" or "HARDENING_STRIKE_MOVE" &&
            native.Id != candidate.Id, candidate));
        PippiTempoCombat.RegisterAdapter<SpectralKnight>((_, native, candidate) => BindWhen(
            native.Id is "HEX" or "SOUL_SLASH" or "SOUL_FLAME" &&
            candidate.Id is "SOUL_SLASH" or "SOUL_FLAME" &&
            (native.Id != "SOUL_FLAME" || candidate.Id != "SOUL_FLAME"), candidate));
        PippiTempoCombat.RegisterAdapter<DevotedSculptor>((_, native, candidate) => BindWhen(
            native.Id is "FORBIDDEN_INCANTATION_MOVE" or "SAVAGE_MOVE" &&
            candidate.Id is "SAVAGE_MOVE", candidate));

        // Rampart has separate ally-alive and enrage loops; never cross those loops.
        PippiTempoCombat.RegisterAdapter<LivingShield>((_, native, candidate) => BindWhen(
            native.Id is "SHIELD_SLAM_MOVE" or "SMASH_MOVE" && native.Id == candidate.Id, candidate));

        // Do not move the opening Dampen into the later bomb/spear cycle or vice versa.
        PippiTempoCombat.RegisterAdapter<MagiKnight>((_, native, candidate) => BindWhen(
            native.Id is "POWER_SHIELD_MOVE" or "DAMPEN_MOVE"
                ? candidate.Id is "POWER_SHIELD_MOVE"
                : native.Id is "PREP_MOVE" or "MAGIC_BOMB" or "RAM_MOVE" &&
                  candidate.Id is "PREP_MOVE" or "MAGIC_BOMB" or "RAM_MOVE", candidate));

        // Do not let the bonus land the owl or remove Soar. During the flight
        // use its own Scrutiny damage and gaze effect without the ground animation.
        PippiTempoCombat.RegisterAdapter<OwlMagistrate>((owl, native, candidate) =>
            native.Id == "JUDICIAL_FLIGHT"
                ? AirborneScrutiny(owl, candidate)
                : BindWhen(
                    native.Id is "MAGISTRATE_SCRUTINY" or "PECK_ASSAULT" or "VERDICT" &&
                    candidate.Id is "MAGISTRATE_SCRUTINY" or "PECK_ASSAULT", candidate));
        PippiTempoCombat.RegisterAdapter<MechaKnight>((knight, native, candidate) =>
            native.Id == "WINDUP_MOVE"
                ? WoundUpFlamethrower(knight, candidate)
                : BindWhen(
                    native.Id is "CHARGE_MOVE" or "FLAMETHROWER_MOVE" or "HEAVY_CLEAVE_MOVE" &&
                    candidate.Id is "FLAMETHROWER_MOVE", candidate));
        PippiTempoCombat.RegisterAdapter<CubexConstruct>((monster, native, candidate) =>
            native.Id is "CHARGE_UP_MOVE" or "REPEATER_BLAST_MOVE" or "REPEATER_BLAST_MOVE_2" or "EXPEL_MOVE"
                ? CubexShot(monster, candidate)
                : null);
        // Let the original move be the sole owner of theft, takeoff and the escape sequence.
        // Attack has separate grounded/hover branches that return to their current stance.
        PippiTempoCombat.RegisterAdapter<ThievingHopper>((_, native, candidate) => BindWhen(
            native.Id is "THIEVERY_MOVE" or "FLUTTER_MOVE" or "HAT_TRICK_MOVE" or "NAB_MOVE" &&
            candidate.Id is "HAT_TRICK_MOVE" or "NAB_MOVE", candidate));
        PippiTempoCombat.RegisterAdapter<LouseProgenitor>((louse, native, candidate) =>
            native.Id == "CURL_AND_GROW_MOVE" ? CurledWeb(louse, candidate) : BindWhen(
                native.Id is "WEB_CANNON_MOVE" or "POUNCE_MOVE" &&
                candidate.Id is "WEB_CANNON_MOVE" or "POUNCE_MOVE", candidate));
        PippiTempoCombat.RegisterAdapter<Tunneler>((tunneler, native, candidate) => native.Id switch
        {
            "BITE_MOVE" => BindWhen(candidate.Id == "BITE_MOVE", candidate),
            "BURROW_MOVE" or "FROM_BELOW_MOVE" => TunnelStrike(tunneler, candidate),
            _ => null,
        });
    }

    private static readonly System.Reflection.MethodInfo? ScrutinyDamage =
        AccessTools.PropertyGetter(typeof(OwlMagistrate), "ScrutinyDamage");
    private static readonly System.Reflection.MethodInfo? FlamethrowerDamage =
        AccessTools.PropertyGetter(typeof(MechaKnight), "FlamethrowerDamage");
    private static readonly System.Reflection.MethodInfo? BlastDamage =
        AccessTools.PropertyGetter(typeof(CubexConstruct), "BlastDamage");
    private static readonly System.Reflection.MethodInfo? ExpelDamage =
        AccessTools.PropertyGetter(typeof(CubexConstruct), "ExpelDamage");
    private static readonly System.Reflection.MethodInfo? WebDamage =
        AccessTools.PropertyGetter(typeof(LouseProgenitor), "WebDamage");
    private static readonly System.Reflection.MethodInfo? FromBelowDamage =
        AccessTools.PropertyGetter(typeof(Tunneler), "FromBelowDamage");

    private static PippiTempoCombat.AdaptedMove? AirborneScrutiny(OwlMagistrate owl, MoveState candidate)
    {
        if (candidate.Id != "MAGISTRATE_SCRUTINY" || ScrutinyDamage?.ReturnType != typeof(int))
            return null;
        return new PippiTempoCombat.AdaptedMove(candidate.Intents, async _ =>
        {
            if (ScrutinyDamage.Invoke(owl, null) is int damage)
                await DamageCmd.Attack(damage).FromMonster(owl).WithNoAttackerAnim()
                    .WithAttackerFx(null, "event:/sfx/enemy/enemy_attacks/owl_magistrate/owl_magistrate_attack_peck")
                    .WithHitFx("vfx/vfx_gaze").Execute(null);
        });
    }

    private static PippiTempoCombat.AdaptedMove? BindWhen(bool allowed, MoveState candidate) =>
        allowed && PippiTempoCombat.NativeAction(candidate) is { } action
            ? new PippiTempoCombat.AdaptedMove(candidate.Intents, action)
            : null;

    private static PippiTempoCombat.AdaptedMove? WoundUpFlamethrower(MechaKnight knight, MoveState candidate)
    {
        if (candidate.Id != "FLAMETHROWER_MOVE" || FlamethrowerDamage?.ReturnType != typeof(int))
            return null;
        // Native Flamethrower's animation ends in ground idle. Keep the active
        // wind-up pose and use the original hit, flame VFX and generated Burns.
        return new PippiTempoCombat.AdaptedMove(candidate.Intents, async targets =>
        {
            if (FlamethrowerDamage.Invoke(null, null) is not int damage)
                return;
            await DamageCmd.Attack(damage).FromMonster(knight).WithNoAttackerAnim()
                .WithAttackerFx(null, "event:/sfx/enemy/enemy_attacks/mechaknight/mechaknight_flamethrower")
                .WithHitVfxNode(target => NFireBurstVfx.Create(target, 0.75f)).Execute(null);
            await CardPileCmd.AddToCombatAndPreview<Burn>(targets, PileType.Hand, 4, null);
        });
    }

    private static PippiTempoCombat.AdaptedMove? CubexShot(CubexConstruct monster, MoveState candidate)
    {
        // Repeater's second ID is the same action; keeping one avoids weighting it twice.
        var getter = candidate.Id switch
        {
            "REPEATER_BLAST_MOVE" => BlastDamage,
            "EXPEL_MOVE" => ExpelDamage,
            _ => null,
        };
        if (getter?.ReturnType != typeof(int))
            return null;
        bool repeater = candidate.Id == "REPEATER_BLAST_MOVE";
        // Original projectiles and Strength, without touching the burrow/charge
        // animation or modifying the persistent charging audio loop.
        return new PippiTempoCombat.AdaptedMove(candidate.Intents, async _ =>
        {
            if (getter.Invoke(monster, null) is not int damage)
                return;
            await DamageCmd.Attack(damage).FromMonster(monster)
                .WithHitCount(repeater ? 1 : 2).WithNoAttackerAnim()
                .WithHitFx("vfx/vfx_attack_blunt", null, "blunt_attack.mp3").Execute(null);
            if (repeater)
                await PowerCmd.Apply<StrengthPower>(new ThrowingPlayerChoiceContext(), monster.Creature, WhitecarRules.Repeater, monster.Creature, null);
        });
    }

    private static PippiTempoCombat.AdaptedMove? CurledWeb(LouseProgenitor louse, MoveState candidate)
    {
        if (candidate.Id != "WEB_CANNON_MOVE" || WebDamage?.ReturnType != typeof(int))
            return null;
        return new PippiTempoCombat.AdaptedMove(candidate.Intents, async targets =>
        {
            if (WebDamage.Invoke(louse, null) is not int damage)
                return;
            await DamageCmd.Attack(damage).FromMonster(louse).WithNoAttackerAnim()
                .WithAttackerFx(null, "event:/sfx/enemy/enemy_attacks/giant_louse/giant_louse_attack_web")
                .WithHitFx("vfx/vfx_attack_blunt").Execute(null);
            await PowerCmd.Apply<FrailPower>(new ThrowingPlayerChoiceContext(), targets, 2m, louse.Creature, null);
        });
    }

    private static PippiTempoCombat.AdaptedMove? TunnelStrike(Tunneler tunneler, MoveState candidate)
    {
        if (candidate.Id != "FROM_BELOW_MOVE" || FromBelowDamage?.ReturnType != typeof(int))
            return null;
        return new PippiTempoCombat.AdaptedMove(candidate.Intents, async _ =>
        {
            if (FromBelowDamage.Invoke(tunneler, null) is not int damage)
                return;
            // The hidden attack animation already returns to hidden idle.
            // Omit the original persistent SpineBoneNode reposition.
            await DamageCmd.Attack(damage).FromMonster(tunneler).WithAttackerAnim("BurrowAttack", 0.25f)
                .WithWaitBeforeHit(1f, 1f)
                .WithAttackerFx(null, "event:/sfx/enemy/enemy_attacks/burrowing_bug/burrowing_bug_hidden_attack")
                .WithHitFx("vfx/vfx_attack_slash").Execute(null);
        });
    }
}
