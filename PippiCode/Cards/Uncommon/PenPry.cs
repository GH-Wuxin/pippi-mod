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
    protected override IEnumerable<DynamicVar> StandardVars => [new DynamicVar("Percent", 50)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        ArgumentNullException.ThrowIfNull(play.Target);
        var target = play.Target;
        int before = target.Block;
        int amount = (int)((long)before * DynamicVars["Percent"].IntValue / 100);
        if (amount == 0)
            return;
        await CreatureCmd.LoseBlock(context, target, amount, Owner.Creature);
        int removed = before - target.Block;
        if (removed > 0 && target.IsHittable)
        {
            if (target.Block > 0)
                PippiAttackAccents.Show(target, AttackAccent.ShieldChip, Math.Clamp(removed / 18f, 0.7f, 1.5f));
            else
                VfxCmd.PlayOnCreatureCenter(target, "vfx/vfx_block_broken");
            await DamageCmd.Attack(removed).FromCard(this, play).Targeting(target)
                .WithPippiHitEffect().ExecutePresented(context, this);
        }
    }

    protected override void UpgradeStandard() => DynamicVars["Percent"].UpgradeValueBy(20);
}
