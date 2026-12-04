using HarmonyLib;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Ascension;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Cards;
using MegaCrit.Sts2.Core.Models.Monsters;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using AdaptedMove = Pippi.PippiCode.Difficulty.PippiTempoCombat.AdaptedMove;

namespace Pippi.PippiCode.Difficulty;

/// <summary>
/// Independent bonus adaptations for enemies whose native move handlers also
/// mutate a phase, idle pose, staged mechanic, or another creature's animation.
/// </summary>
internal static class PippiTempoSpecialMoves
{
    private static readonly Func<MonsterModel, string>? AttackSfx =
        AccessTools.PropertyGetter(typeof(MonsterModel), "AttackSfx")?.CreateDelegate<Func<MonsterModel, string>>();

    internal static void Register(Harmony harmony)
    {
        PippiTempoCombat.RegisterAdapter<FuzzyWurmCrawler>((monster, _, candidate) =>
            candidate.Id switch
            {
                // The two Acid Goop states use the same damage; use one candidate to avoid doubling its odds.
                "ACID_GOOP" => new(candidate.Intents, _ => Attack(monster, Deadly(6, 4),
                    "vfx/vfx_attack_slash", AttackSfx?.Invoke(monster))),
                "INHALE" => new(candidate.Intents, _ => Buff<StrengthPower>(monster, WhitecarRules.Inhale)),
                _ => null,
            });

        PippiTempoCombat.RegisterAdapter<BowlbugRock>((monster, _, candidate) =>
            candidate.Id == "HEADBUTT_MOVE"
                ? new(candidate.Intents, _ => Attack(monster, BowlbugRock.HeadbuttDamage,
                    "vfx/vfx_attack_blunt", AttackSfx?.Invoke(monster), "Attack", 0.3f))
                : null);

        PippiTempoCombat.RegisterAdapter<TestSubject>((monster, native, candidate) =>
        {
            return native.Id switch
            {
                "BITE_MOVE" or "SKULL_BASH_MOVE" when candidate.Id is "BITE_MOVE" or "SKULL_BASH_MOVE"
                    => Native(candidate),
                "MULTI_CLAW_MOVE" when candidate.Id == "MULTI_CLAW_MOVE" => Native(candidate),
                "PHASE3_LACERATE_MOVE" or "BIG_POUNCE" or "BURNING_GROWL_MOVE"
                    when candidate.Id is "PHASE3_LACERATE_MOVE" or "BIG_POUNCE" => Native(candidate),
                "PHASE3_LACERATE_MOVE" or "BIG_POUNCE" or "BURNING_GROWL_MOVE"
                    when candidate.Id == "BURNING_GROWL_MOVE" => new(candidate.Intents, async targets =>
                    {
                        // Do not change its body color, play the growth/burn animation, or touch its form.
                        await CardPileCmd.AddToCombatAndPreview<Burn>(targets, PileType.Discard, Deadly(5, 3) + (WhitecarRules.Active ? 1 : 0), null);
                        await Buff<StrengthPower>(monster, Deadly(3, 2) + (AscensionHelper.IsDread() ? 3 : 0));
                    }),
                _ => null,
            };
        });

        PippiTempoCombat.RegisterAdapter<CeremonialBeast>((monster, native, candidate) =>
        {
            // The first-phase charge never runs during the second-phase stomp cycle.
            if (monster.IsInSecondPhase)
                return candidate.Id is "BEAST_CRY_MOVE" or "STOMP_MOVE" or "CRUSH_MOVE" ? Native(candidate) : null;

            if (native.Id is not ("STAMP_MOVE" or "PLOW_MOVE") || candidate.Id != "PLOW_MOVE")
                return null;

            return new(candidate.Intents, async _ =>
            {
                // Reproduce the charge effects without changing InMidCharge or triggering Plow/EndPlow.
                await Attack(monster, Deadly(20, 18), "vfx/vfx_attack_blunt",
                    "event:/sfx/enemy/enemy_attacks/ceremonial_beast/ceremonial_beast_plow");
                if (monster.Creature.HasPower<PlowPower>())
                    await Buff<StrengthPower>(monster, (AscensionHelper.IsDread() ? 3 : 2) + (WhitecarRules.Active ? 2 : 0));
                await WhitecarRules.PlowRitual(monster);
            });
        });

        PippiTempoCombat.RegisterAdapter<ToughEgg>((monster, native, candidate) =>
            candidate.Id == "NIBBLE_MOVE" && (monster.IsHatched || native.Id == "HATCH_MOVE")
                ? Native(candidate)
                : null);

        PippiTempoCombat.RegisterAdapter<DecimillipedeSegment>((monster, native, candidate) =>
        {
            if (native.Id is "DEAD_MOVE" or "REATTACH_MOVE")
                return null;
            // Do not run AnimSegmentsAttack: its coordinated triggers affect other segments.
            return candidate.Id switch
            {
                "WRITHE_MOVE" => new(candidate.Intents, _ => Attack(monster, Deadly(6, 5),
                    "vfx/vfx_attack_blunt", "event:/sfx/enemy/enemy_attacks/decimillipede/decimillipede_attack_triple", hits: WhitecarRules.Active ? 3 : 2)),
                "BULK_MOVE" => new(candidate.Intents, async _ =>
                {
                    await Attack(monster, Deadly(7, 6), "vfx/vfx_attack_blunt",
                        "event:/sfx/enemy/enemy_attacks/decimillipede/decimillipede_attack_buff");
                    await WhitecarRules.GroupStrength(new ThrowingPlayerChoiceContext(), monster.Creature, 2, monster.Creature, null);
                }),
                "CONSTRICT_MOVE" => new(candidate.Intents, async targets =>
                {
                    await Attack(monster, Deadly(9, 8), "vfx/vfx_attack_blunt",
                        "event:/sfx/enemy/enemy_attacks/decimillipede/decimillipede_attack_weaken");
                    await PowerCmd.Apply<WeakPower>(new ThrowingPlayerChoiceContext(), targets, 1,
                        monster.Creature, null);
                }),
                _ => null,
            };
        });


    }

    private static AdaptedMove? Native(MoveState move) =>
        PippiTempoCombat.NativeAction(move) is { } action ? new(move.Intents, action) : null;

    private static int Deadly(int high, int low) =>
        AscensionHelper.GetValueIfAscension(AscensionLevel.DeadlyEnemies, high, low);

    private static Task Buff<T>(MonsterModel monster, int amount) where T : PowerModel =>
        PowerCmd.Apply<T>(new ThrowingPlayerChoiceContext(), monster.Creature, amount, monster.Creature, null);

    private static async Task Attack(MonsterModel monster, int damage, string impact, string? sfx,
        string? trigger = null, float delay = 0, int hits = 1)
    {
        var attack = DamageCmd.Attack(damage).WithHitCount(hits).FromMonster(monster)
            .OnlyPlayAnimOnce().WithAttackerFx(null, sfx).WithHitFx(impact);
        if (trigger == null)
            attack.WithNoAttackerAnim();
        else
            attack.WithAttackerAnim(trigger, delay);
        await attack.Execute(null);
    }
}
