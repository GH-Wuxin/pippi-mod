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
        [new PeakDamageVar(35, 8), new PeakValueVar("Splash", 10, 2), new DynamicVar("Recoil", 5)];
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        Light ? [] : [HoverTipFactory.FromPower<VulnerablePower>()];

    protected override Task OnPlay(PlayerChoiceContext context, CardPlay play) =>
        Light ? Character.ChartRules.For(play.Player).Play(context, play) : PlayStandard(context, play);

    private async Task PlayStandard(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        ArgumentNullException.ThrowIfNull(cardPlay.Target);
        var target = cardPlay.Target;
        var enemiesToRight = PippiFight.EnemiesFromLeft(CombatState!).SkipWhile(enemy => enemy != target).Skip(1).ToArray();
        await PowerCmd.Apply<VulnerablePower>(choiceContext, target, 1, Owner.Creature, this);
        await PippiCardAttacks.AttackTarget(choiceContext, this, cardPlay, 8);
        var right = enemiesToRight.FirstOrDefault(enemy => enemy.IsHittable);
        using var bounce = right is null ? null : PippiSignatureAttack.Begin(Owner.Creature,
            SignatureAttack.OveraimBounce, PippiCardAttacks.EnemyHitEffect, [target, right]);
        var followUp = new DamageTargetData(right ?? Owner.Creature)
        {
            hitVfx = right is null ? null : PippiCardAttacks.EnemyHitEffect,
            playVfxOnCreatureCenter = true
        };
        if (right is null)
            PippiSignatureAttack.HoldOveraimRecoil(Owner.Creature);
        var damage = await CreatureCmd.Damage(choiceContext, new[] { followUp },
            DynamicVars[right is null ? "Recoil" : "Splash"].IntValue + (right is null ? 0 : 2 * PippiBalance.PeakTier(Owner)), ValueProp.Unpowered, Owner.Creature, this, cardPlay);
        bool recoil = right is null && damage.Any(result => result.Receiver == Owner.Creature && result.TotalDamage > 0);
        if (!PippiSignatureAttack.CompleteOveraim(Owner.Creature, recoil) && recoil)
            PippiAttackAccents.Recoil(Owner.Creature);
    }

    protected override void UpgradeStandard()
    {
        DynamicVars.Damage.UpgradeValueBy(15);
        DynamicVars["Splash"].UpgradeValueBy(5);
        DynamicVars["Recoil"].UpgradeValueBy(-2);
    }
}
