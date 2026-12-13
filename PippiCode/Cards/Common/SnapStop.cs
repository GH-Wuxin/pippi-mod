using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using Pippi.PippiCode.Character;

namespace Pippi.PippiCode.Cards;

public sealed class SnapStop() : PippiCard(1, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy)
{
    private const int PeakBonus = 4;

    public override bool GainsBlock => true;
    protected override IEnumerable<DynamicVar> StandardVars =>
        [new PeakDamageVar(14, PeakBonus), new GrowthBlockVar(7, halfGrowth: true)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        await PippiCardAttacks.AttackTarget(context, this, play, PeakBonus);
        if (Owner.Creature.IsAlive)
            await PippiBalance.GainGrowthBlock(context, play, DynamicVars.Block.BaseValue, halfGrowth: true);
    }

    protected override void UpgradeStandard()
    {
        DynamicVars.Damage.UpgradeValueBy(4);
        DynamicVars.Block.UpgradeValueBy(3);
    }
}
