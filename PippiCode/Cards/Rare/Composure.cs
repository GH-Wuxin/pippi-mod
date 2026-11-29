using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using Pippi.PippiCode.Character;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.ValueProps;

namespace Pippi.PippiCode.Cards;

public sealed class Composure() : PippiCard(1, CardType.Power, CardRarity.Rare, TargetType.Self)
{
    public override bool GainsBlock => true;
    protected override IEnumerable<DynamicVar> StandardVars =>
        [new DynamicVar("Bpm", 40), new DynamicVar("Pp", 100), new BlockVar(12, ValueProp.Move)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (PippiEconomyClaims.TryClaim(this, "Composure"))
            PippiFight.For(Owner.Creature)?.AddPowerPp(PowerStyle.Composure, DynamicVars["Pp"].IntValue);
        PippiPowerDisplay.Claim(Owner.Creature, PowerStyle.Composure);
        await GainBpm(choiceContext, DynamicVars["Bpm"].IntValue);
        if (Light)
            await GainCombo(choiceContext, cardPlay, DynamicVars["Combo"].IntValue);
        await CreatureCmd.GainBlock(Owner.Creature, DynamicVars.Block, cardPlay);
    }

    protected override void UpgradeStandard()
    {
        DynamicVars["Bpm"].UpgradeValueBy(20);
        DynamicVars["Pp"].UpgradeValueBy(50);
        DynamicVars.Block.UpgradeValueBy(6);
    }
}
