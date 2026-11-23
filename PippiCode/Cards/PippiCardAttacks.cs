using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Commands.Builders;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;

namespace Pippi.PippiCode.Cards;

/// <summary>Peak BPM changes the base hit, before the native Strength/Weak/Vulnerable pipeline.</summary>
internal static class PippiCardAttacks
{
    internal static AttackCommand Create(PippiCard card, CardPlay play, int coefficient, int divisor = 1) =>
        DamageCmd.Attack(card.DynamicVars.Damage.BaseValue + coefficient * (PippiBalance.PeakTier(card.Owner) / divisor))
            .FromCard(card, play).WithHitFx("vfx/vfx_attack_slash");

    internal static Task AttackTarget(PlayerChoiceContext context, PippiCard card, CardPlay play,
        int coefficient, int hitCount = 1)
    {
        ArgumentNullException.ThrowIfNull(play.Target);
        return Create(card, play, coefficient).Targeting(play.Target).WithHitCount(hitCount).Execute(context);
    }
}
