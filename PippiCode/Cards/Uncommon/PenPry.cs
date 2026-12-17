using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using Pippi.PippiCode.Character;
using Pippi.PippiCode.Difficulty;

namespace Pippi.PippiCode.Cards;

public sealed class PenPry() : PippiCard(1, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> StandardVars => [new DynamicVar("Percent", 100)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        ArgumentNullException.ThrowIfNull(play.Target);
        var target = play.Target;
        var stripped = await HiddenCombat.StripBlock(context, target, DynamicVars["Percent"].IntValue, Owner.Creature);
        if (!Light && stripped.Removed <= 0)
        {
            PippiAttackAccents.Show(Owner.Creature, AttackAccent.PryGlance);
            return;
        }
        if (target.IsHittable)
        {
            if (stripped.Removed >= 1000 && target.Monster is Act4.Ppy boss)
                boss.Banter.Pried();
            int removed = (int)Math.Min(int.MaxValue, stripped.Removed);
            int damage = Light ? (int)Math.Min(int.MaxValue, removed + (long)DynamicVars.Damage.IntValue)
                : IsUpgraded ? (int)Math.Min(int.MaxValue, 2L * stripped.Removed) : removed;
            var attack = DamageCmd.Attack(damage).FromCard(this, play).Targeting(target).WithPippiHitEffect();
            using var motion = PippiSignatureAttack.Begin(Owner.Creature, SignatureAttack.PenPry,
                PippiCardAttacks.EnemyHitEffect, [target], attack, removed);
            if (stripped.BrokeHidden || (target.Block == 0 && HiddenCombat.VisibleLayer(target) == 0))
                VfxCmd.PlayOnCreatureCenter(target, "vfx/vfx_block_broken");
            else if (motion is null)
                PippiAttackAccents.Show(target, AttackAccent.ShieldChip, Math.Clamp(removed / 18f, 0.7f, 1.5f));
            await attack.Execute(context);
        }
    }

    protected override void UpgradeStandard() { }
}
