using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models;
using Pippi.PippiCode.Powers;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models.Powers;
using Pippi.PippiCode.Character;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;

namespace Pippi.PippiCode.Cards;

public sealed class Overaim() : PippiCard(2, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> StandardVars =>
        [new PeakDamageVar(44, 8), new PeakValueVar("Splash", 22, 2)];

    protected override Task OnPlay(PlayerChoiceContext context, CardPlay play) =>
        Light ? Character.ChartRules.For(play.Player).Play(context, play) : PlayStandard(context, play);

    private async Task PlayStandard(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        ArgumentNullException.ThrowIfNull(cardPlay.Target);
        var target = cardPlay.Target;
        var enemiesToRight = PippiFight.EnemiesFromLeft(CombatState!).SkipWhile(enemy => enemy != target).Skip(1).ToArray();
        await PippiCardAttacks.AttackTarget(choiceContext, this, cardPlay, 8);
        var right = enemiesToRight.FirstOrDefault(enemy => enemy.IsHittable);
        if (right != null)
        {
            using var bounce = PippiSignatureAttack.Begin(Owner.Creature,
                SignatureAttack.OveraimBounce, PippiCardAttacks.EnemyHitEffect, [target, right]);
            var followUp = new DamageTargetData(right)
            {
                hitVfx = PippiCardAttacks.EnemyHitEffect,
                playVfxOnCreatureCenter = true
            };
            await CreatureCmd.Damage(choiceContext, new[] { followUp },
                DynamicVars["Splash"].IntValue + 2 * PippiBalance.PeakTier(Owner),
                ValueProp.Unpowered, Owner.Creature, this, cardPlay);
        }
        PippiSignatureAttack.CompleteOveraim(Owner.Creature, false);
    }

    protected override void UpgradeStandard()
    {
        DynamicVars.Damage.UpgradeValueBy(15);
        DynamicVars["Splash"].UpgradeValueBy(5);
    }
}
