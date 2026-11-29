using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using Pippi.PippiCode.Character;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using Pippi.PippiCode.Powers;

namespace Pippi.PippiCode.Cards;

public sealed class HarumachiClover() : BeatmapCard(2, CardType.Power, CardRarity.Rare, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> StandardVars =>
        [new EnergyVar(2), new CardsVar(2), new PowerVar<StrengthPower>("Strength", 5), new PowerVar<DexterityPower>("Dexterity", 5)];

    protected override async Task PlayBeatmap(PlayerChoiceContext context, CardPlay play)
    {
        var clover = (HarumachiCloverPower)ModelDb.Power<HarumachiCloverPower>().ToMutable();
        clover.Energy = DynamicVars.Energy.IntValue;
        clover.Cards = DynamicVars.Cards.IntValue;
        await PowerCmd.Apply(context, clover, Owner.Creature, 4, Owner.Creature, this);
        await PowerCmd.Apply<StrengthPower>(context, Owner.Creature, DynamicVars["Strength"].BaseValue, Owner.Creature, this);
        await PowerCmd.Apply<DexterityPower>(context, Owner.Creature, DynamicVars["Dexterity"].BaseValue, Owner.Creature, this);
    }

    protected override void UpgradeStandard()
    {
        EnergyCost.UpgradeBy(-1);
        DynamicVars.Energy.UpgradeValueBy(1);
        DynamicVars.Cards.UpgradeValueBy(1);
        DynamicVars["Strength"].UpgradeValueBy(5);
        DynamicVars["Dexterity"].UpgradeValueBy(5);
    }
}
