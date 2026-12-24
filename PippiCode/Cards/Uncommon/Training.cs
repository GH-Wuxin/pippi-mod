using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.HoverTips;
using Pippi.PippiCode.Powers;

namespace Pippi.PippiCode.Cards;

public sealed class Marathon() : PippiCard(0, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    protected override bool HasEnergyCostX => true;
    protected override IEnumerable<CardKeyword> StandardKeywords => [CardKeyword.Exhaust];
    protected override IEnumerable<DynamicVar> StandardVars => Light ? [] : [new CardsVar(2)];
    protected override void UpgradeStandard() => DynamicVars.Cards.UpgradeValueBy(1);

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        int x = ResolveEnergyXValue();
        if (x <= 0) return;
        if (Light)
        {
            var guard = await PowerCmd.Apply<MarathonBlockPower>(context, Owner.Creature, 2 * x, Owner.Creature, this);
            if (guard != null) guard.DynamicVars["TurnBlock"].BaseValue = DynamicVars["TurnBlock"].IntValue;
            return;
        }
        var power = await PowerCmd.Apply<MarathonPower>(context, Owner.Creature, x, Owner.Creature, this);
        if (power != null) power.DynamicVars.Cards.BaseValue = DynamicVars.Cards.IntValue;
    }
}

public sealed class LongStreamPractice() : PippiCard(0, CardType.Power, CardRarity.Uncommon, TargetType.Self)
{
    protected override bool HasEnergyCostX => true;
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.FromPower<BpmPower>(), HoverTipFactory.FromPower<ComboPower>()];
    protected override void UpgradeStandard() { }

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        int units = ResolveEnergyXValue() + (IsUpgraded ? 1 : 0);
        if (units > 0)
            await PowerCmd.Apply<LongStreamPracticePower>(context, Owner.Creature, units * (Light ? 5 : 10), Owner.Creature, this);
    }
}
