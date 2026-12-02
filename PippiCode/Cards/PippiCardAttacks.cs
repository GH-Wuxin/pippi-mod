using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Commands.Builders;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using Pippi.PippiCode.Character;

namespace Pippi.PippiCode.Cards;

/// <summary>Peak BPM changes the base hit, before the native Strength/Weak/Vulnerable pipeline.</summary>
internal static class PippiCardAttacks
{
    internal const string EnemyHitEffect = "vfx/pippi_enemy_hit";

    internal static AttackCommand WithPippiHitEffect(this AttackCommand attack, string effect = EnemyHitEffect) =>
        attack.WithHitFx(effect).SpawningHitVfxOnEachCreature();

    internal static AttackCommand Create(PippiCard card, CardPlay play, int coefficient,
        int divisor = 1, string hitEffect = EnemyHitEffect) =>
        DamageCmd.Attack(card.DynamicVars.Damage.BaseValue + coefficient * (PippiBalance.PeakTier(card.Owner) / divisor))
            .FromCard(card, play).WithPippiHitEffect(hitEffect);

    internal static Task AttackTarget(PlayerChoiceContext context, PippiCard card, CardPlay play,
        int coefficient, int hitCount = 1, int phase = 0)
    {
        ArgumentNullException.ThrowIfNull(play.Target);
        return Create(card, play, coefficient).Targeting(play.Target).WithHitCount(hitCount)
            .ExecutePresented(context, card, phase, play.Target);
    }
}
