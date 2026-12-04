using HarmonyLib;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Monsters;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using static Pippi.PippiCode.Difficulty.PippiTempoCombat;

namespace Pippi.PippiCode.Difficulty;

internal static class PippiTempoBossMoves
{
    private static readonly Func<MonsterModel, string>? AttackSfx =
        AccessTools.PropertyGetter(typeof(MonsterModel), "AttackSfx")?.CreateDelegate<Func<MonsterModel, string>>();

    internal static void Register(Harmony _)
    {
        // Intensity upgrades all Withers and grows a counter. Use the hourglass's other
        // two real moves even on the round when Intensity is the scheduled native action.
        RegisterAdapter<Aeonglass>((_, native, candidate) =>
            native.Id is "EBB_MOVE" or "EYE_LASERS_MOVE" or "INCREASING_INTENSITY_MOVE" &&
            candidate.Id is "EBB_MOVE" or "EYE_LASERS_MOVE" ? Native(candidate) : null);

        RegisterAdapter<Crusher>((monster, native, candidate) =>
            CrusherMove(native.Id) && CrusherMove(candidate.Id) && NativeAction(candidate) is { } action
                ? new AdaptedMove(candidate.Intents, targets =>
                {
                    // Its left claw already plays the native attack/buff animation.
                    UseExternalBonusAnimation(monster.Creature);
                    return action(targets);
                }) : null);

        RegisterRocket();
        RegisterKnowledgeDemon();
        RegisterSoulFysh();
        RegisterWaterfall();
        RegisterFakeMerchant();

        // The exact event subclass reuses the Flail Knight's native callbacks.
        RegisterNativePool<MysteriousKnight>("WAR_CHANT", "FLAIL_MOVE", "RAM_MOVE");

        RegisterAdapter<LagavulinMatriarch>((monster, native, candidate) =>
            monster.IsAwake && AwakeMove(native.Id) && AwakeMove(candidate.Id) ? Native(candidate) : null);

        RegisterAdapter<TorchHeadAmalgam>((_, native, candidate) => native.Id switch
        {
            "STRONG_TACKLE_MOVE" or "TACKLE_2_MOVE" when candidate.Id == "TACKLE_2_MOVE" => Native(candidate),
            // Beam writes the laser-control bone. Keep it as a native action, but use
            // the creature's real late-cycle tackles for the bonus during that cycle.
            "BEAM_MOVE" or "TACKLE_3_MOVE" or "TACKLE_4_MOVE"
                when candidate.Id is "TACKLE_3_MOVE" or "TACKLE_4_MOVE" => Native(candidate),
            _ => null
        });
    }

    private static AdaptedMove? Native(MoveState candidate) => NativeAction(candidate) is { } action
        ? new(candidate.Intents, action) : null;

    private static bool CrusherMove(string id) =>
        id is "THRASH_MOVE" or "ENLARGING_STRIKE_MOVE" or "BUG_STING_MOVE" or "ADAPT_MOVE" or "GUARDED_STRIKE_MOVE";

    private static bool AwakeMove(string id) =>
        id is "SLASH_MOVE" or "SLASH2_MOVE" or "DISEMBOWEL_MOVE" or "SOUL_SIPHON_MOVE";

    private static void RegisterRocket()
    {
        var snapDamage = GetInt<Rocket>("CalculatingDamage");
        var slamDamage = GetInt<Rocket>("PreciseSmashDamage");
        RegisterAdapter<Rocket>((monster, native, candidate) =>
        {
            if (native.Id is not ("CALCULATING_MOVE" or "PRECISE_SMASH_MOVE" or "PRECISE_SMASH_MOVE_2"
                or "CHARGE_UP_MOVE" or "ROCKET_CLAW_MOVE"))
                return null;

            if (candidate.Id is not ("CALCULATING_MOVE" or "PRECISE_SMASH_MOVE"))
                return null;

            if (native.Id is "CALCULATING_MOVE" or "PRECISE_SMASH_MOVE" or "PRECISE_SMASH_MOVE_2" &&
                NativeAction(candidate) is { } action)
                return new(candidate.Intents, targets =>
                {
                    UseExternalBonusAnimation(monster.Creature);
                    return action(targets);
                });

            // The regular claw animation enqueues the right idle loop, which would erase
            // the charge/rest loop after Charge Up/Rocket Claw. Keep this variant's
            // native damage and hit/source audio, without operating the persistent rig.
            bool snap = candidate.Id == "CALCULATING_MOVE";
            var damage = snap ? snapDamage : slamDamage;
            return damage == null ? null : new(candidate.Intents, async _ =>
            {
                await DamageCmd.Attack(damage(monster)).FromMonster(monster).WithNoAttackerAnim()
                    .WithAttackerFx(null, snap
                        ? "event:/sfx/enemy/enemy_attacks/kaiser_crab/kaiser_crab_right_attack_snap"
                        : "event:/sfx/enemy/enemy_attacks/kaiser_crab/kaiser_crab_right_attack_slam")
                    .WithHitFx("vfx/vfx_attack_slash").Execute(null);
            });
        });
    }

    private static void RegisterKnowledgeDemon()
    {
        var slapDamage = GetInt<KnowledgeDemon>("SlapDamage");
        RegisterAdapter<KnowledgeDemon>((monster, native, candidate) =>
        {
            if (native.Id is not ("CURSE_OF_KNOWLEDGE_MOVE" or "SLAP_MOVE" or "KNOWLEDGE_OVERWHELMING_MOVE"
                or "PONDER_MOVE") || candidate.Id != "SLAP_MOVE" || slapDamage == null ||
                NativeAction(candidate) is not { } nativeSlap)
                return null;
            // Curse owns its selection screen; Overwhelming/Ponder own the burn state.
            // Slap is a genuine move in either case, but its ordinary animator returns
            // to the unburnt idle pose, so use its audio/impact alone while burnt.
            return new(candidate.Intents, async targets =>
            {
                if (!monster.IsBurnt) await nativeSlap(targets);
                else await DamageCmd.Attack(slapDamage(monster)).FromMonster(monster).WithNoAttackerAnim()
                    .WithAttackerFx(null, "event:/sfx/enemy/enemy_attacks/knowledge_demon/knowledge_demon_slap")
                    .WithHitFx("vfx/vfx_attack_blunt", null, "blunt_attack.mp3").Execute(null);
            });
        });
    }

    private static void RegisterSoulFysh()
    {
        var deGasDamage = GetInt<SoulFysh>("DeGasDamage");
        RegisterAdapter<SoulFysh>((monster, native, candidate) =>
        {
            if (native.Id is not ("BECKON_MOVE" or "DE_GAS_MOVE" or "GAZE_MOVE" or "FADE_MOVE" or "SCREAM_MOVE"))
                return null;
            if (native.Id == "FADE_MOVE" || (monster.IsInvisible && native.Id != "SCREAM_MOVE"))
            {
                if (candidate.Id != "DE_GAS_MOVE" || deGasDamage == null)
                    return null;
                // In the phased-out pose, a normal heavy attack would return to the
                // visible idle. Keep De Gas's original damage and slash without that.
                return new(candidate.Intents, async _ =>
                {
                    await DamageCmd.Attack(deGasDamage(monster)).FromMonster(monster).WithNoAttackerAnim()
                        .WithAttackerFx(null, AttackSfx?.Invoke(monster)).WithHitFx("vfx/vfx_attack_slash").Execute(null);
                });
            }
            return candidate.Id is "BECKON_MOVE" or "DE_GAS_MOVE" or "GAZE_MOVE" ? Native(candidate) : null;
        });
    }

    private static void RegisterWaterfall()
    {
        var stompDamage = GetInt<WaterfallGiant>("StompDamage");
        var ramDamage = GetInt<WaterfallGiant>("RamDamage");
        var pressureDamage = GetInt<WaterfallGiant>("PressureUpDamage");
        RegisterAdapter<WaterfallGiant>((monster, native, candidate) =>
        {
            if (native.Id is not ("PRESSURIZE_MOVE" or "STOMP_MOVE" or "RAM_MOVE" or "SIPHON_MOVE"
                or "PRESSURE_GUN_MOVE" or "PRESSURE_UP_MOVE"))
                return null;

            var data = candidate.Id switch
            {
                "STOMP_MOVE" => (Damage: stompDamage, Animation: "AttackDebuff", Delay: .3f, Sound: "stomp", Weak: true),
                "RAM_MOVE" => (Damage: ramDamage, Animation: "Attack", Delay: .3f, Sound: "kick", Weak: false),
                "PRESSURE_UP_MOVE" => (Damage: pressureDamage, Animation: "AttackBuff", Delay: .15f, Sound: "stomp", Weak: false),
                _ => default
            };
            if (data.Damage == null)
                return null;

            // Steam and its repeating animated build-up advance the original phase.
            // Keep the actual base damage/Weak/SFX, not the steam charge or its intent.
            return new(candidate.Intents.Where(i => i.IntentType != IntentType.Buff).ToArray(), async targets =>
            {
                await DamageCmd.Attack(data.Damage(monster)).FromMonster(monster)
                    .WithAttackerAnim(data.Animation, data.Delay)
                    .WithAttackerFx(null, "event:/sfx/enemy/enemy_attacks/waterfall_giant/waterfall_giant_attack_" + data.Sound)
                    .WithHitFx("vfx/vfx_attack_blunt").Execute(null);
                if (data.Weak)
                    await PowerCmd.Apply<WeakPower>(new ThrowingPlayerChoiceContext(), targets, 1m, monster.Creature, null);
            });
        });
    }

    private static Func<T, int>? GetInt<T>(string property) where T : MonsterModel
    {
        var getter = AccessTools.PropertyGetter(typeof(T), property);
        return getter?.ReturnType == typeof(int) && !getter.IsStatic && getter.GetParameters().Length == 0
            ? getter.CreateDelegate<Func<T, int>>() : null;
    }

    private static bool MerchantMove(string id) =>
        id is "SWIPE_MOVE" or "SPEW_COINS_MOVE" or "THROW_RELIC_MOVE" or "ENRAGE_MOVE";

    private static void RegisterFakeMerchant()
    {
        var swipe = GetInt<FakeMerchantMonster>("SwipeDamage");
        var relic = GetInt<FakeMerchantMonster>("ThrowRelicDamage");
        RegisterAdapter<FakeMerchantMonster>((monster, native, candidate) =>
        {
            if (!MerchantMove(native.Id) || !MerchantMove(candidate.Id) ||
                (candidate.Id == "SWIPE_MOVE" && swipe == null) ||
                (candidate.Id == "THROW_RELIC_MOVE" && relic == null))
                return null;
            // The dialogue belongs to the event's native action, not the bonus.
            return new(candidate.Intents, async targets =>
            {
                if (candidate.Id == "ENRAGE_MOVE")
                {
                    await CreatureCmd.TriggerAnim(monster.Creature, "Cast", .5f);
                    await PowerCmd.Apply<StrengthPower>(new ThrowingPlayerChoiceContext(), monster.Creature, 2m, monster.Creature, null);
                    return;
                }
                var (damage, hits, animation) = candidate.Id switch
                {
                    "SWIPE_MOVE" => (swipe!(monster), 1, "Attack"),
                    "SPEW_COINS_MOVE" => (2, WhitecarRules.MerchantHits, "spew"),
                    _ => (relic!(monster), 1, "throw")
                };
                await DamageCmd.Attack(damage).FromMonster(monster).WithHitCount(hits).OnlyPlayAnimOnce()
                    .WithAttackerAnim(animation, .15f).WithAttackerFx(null, AttackSfx?.Invoke(monster))
                    .WithHitFx("vfx/vfx_attack_slash").Execute(null);
                if (candidate.Id == "THROW_RELIC_MOVE")
                    await PowerCmd.Apply<FrailPower>(new ThrowingPlayerChoiceContext(), targets, WhitecarRules.MerchantFrail, monster.Creature, null);
            });
        });
    }
}
