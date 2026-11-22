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
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromPower<BpmPower>()];

    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DamageVar(16, ValueProp.Move), new DynamicVar("Strip", 14)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        ArgumentNullException.ThrowIfNull(cardPlay.Target);
        bool steal = CurrentBpm >= 200;
        var target = cardPlay.Target;
        int before = target.Block;
        int requested = Math.Min(before, DynamicVars["Strip"].IntValue);
        if (requested > 0)
        {
            await CreatureCmd.LoseBlock(choiceContext, target, requested, Owner.Creature);
            int removed = Math.Clamp(before - target.Block, 0, requested);
            if (steal && removed > 0)
                await CreatureCmd.GainBlock(Owner.Creature, removed, ValueProp.Unpowered, cardPlay);
        }
        await AttackTarget(choiceContext, cardPlay);
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(4);
        DynamicVars["Strip"].UpgradeValueBy(6);
    }
}
