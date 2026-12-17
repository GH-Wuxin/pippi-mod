using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.Powers;
using Pippi.PippiCode.Character;

namespace Pippi.PippiCode.Cards;

public sealed class GuideRing() : PippiCard(1, CardType.Skill, CardRarity.Common, TargetType.AnyEnemy)
{
    public override bool GainsBlock => true;
    protected override IEnumerable<DynamicVar> StandardVars =>
        [new DynamicVar("Vulnerable", 2), new GrowthBlockVar(12)];
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.FromPower<VulnerablePower>()];

    protected override Task OnPlay(PlayerChoiceContext context, CardPlay play) =>
        Light ? Character.ChartRules.For(play.Player).Play(context, play) : PlayStandard(context, play);

    private async Task PlayStandard(PlayerChoiceContext context, CardPlay play)
    {
        ArgumentNullException.ThrowIfNull(play.Target);
        await PippiAttackAccents.ApplyVulnerable(context, play.Target, DynamicVars["Vulnerable"].IntValue,
            Owner.Creature, this);
        await PippiBalance.GainGrowthBlock(context, play, DynamicVars.Block.BaseValue);
    }

    protected override void UpgradeStandard()
    {
        DynamicVars["Vulnerable"].UpgradeValueBy(1);
        DynamicVars.Block.UpgradeValueBy(4);
    }
}
