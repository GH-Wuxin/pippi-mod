using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using Pippi.PippiCode.Character;
using Pippi.PippiCode.Powers;

namespace Pippi.PippiCode.Cards;

public sealed class GripTape() : PippiCard(1, CardType.Skill, CardRarity.Common, TargetType.Self)
{
    public override bool GainsBlock => true;
    protected override IEnumerable<CardKeyword> StandardKeywords => [CardKeyword.Retain];
    protected override IEnumerable<DynamicVar> StandardVars => [new GrowthBlockVar(12)];
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        Light ? [HoverTipFactory.FromPower<ComboPower>()] : [];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        await PippiBalance.GainGrowthBlock(context, play, DynamicVars.Block.BaseValue);
        if (!Light)
        {
            await PowerCmd.Apply<MegaCrit.Sts2.Core.Models.Powers.BlurPower>(context, Owner.Creature, 1, Owner.Creature, this);
            return;
        }
        var owner = Owner.Creature;
        if (owner.HasPower<ComboPower>() && !owner.HasPower<GripTapePower>())
            await PowerCmd.Apply<GripTapePower>(context, owner, 1, owner, this);
    }

    protected override void UpgradeStandard() => DynamicVars.Block.UpgradeValueBy(4);
}
