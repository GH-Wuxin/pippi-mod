using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using Pippi.PippiCode.Character;
using Pippi.PippiCode.Powers;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;

namespace Pippi.PippiCode.Cards;

public sealed class PenPry() : PippiCard(1, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> StandardVars => [new DynamicVar("Percent", 100)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        ArgumentNullException.ThrowIfNull(play.Target);
        var target = play.Target;
        int before = target.Block;
        int amount = (int)((long)before * DynamicVars["Percent"].IntValue / 100);
        if (amount == 0)
        {
            PippiAttackAccents.Show(Owner.Creature, AttackAccent.PryGlance);
            return;
        }
        await CreatureCmd.LoseBlock(context, target, amount, Owner.Creature);
        int removed = before - target.Block;
        if (removed > 0 && target.IsHittable)
        {
            if (removed >= 1000 && target.Monster is Act4.Ppy boss)
                boss.Banter.Pried();
            int damage = !Light && IsUpgraded ? (int)Math.Min(int.MaxValue, 2L * removed) : removed;
            var attack = DamageCmd.Attack(damage).FromCard(this, play).Targeting(target).WithPippiHitEffect();
            using var motion = PippiSignatureAttack.Begin(Owner.Creature, SignatureAttack.PenPry,
                PippiCardAttacks.EnemyHitEffect, [target], attack, removed);
            if (target.Block == 0)
                VfxCmd.PlayOnCreatureCenter(target, "vfx/vfx_block_broken");
            else if (motion is null)
                PippiAttackAccents.Show(target, AttackAccent.ShieldChip, Math.Clamp(removed / 18f, 0.7f, 1.5f));
            await attack.Execute(context);
        }
    }

    protected override void UpgradeStandard() { }
}
