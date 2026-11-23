using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;
using Pippi.PippiCode.Character;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using Pippi.PippiCode.Powers;

namespace Pippi.PippiCode.Cards;

public sealed class ComboBreak() : PippiCard(1, CardType.Power, CardRarity.Uncommon, TargetType.Self)
{
    public override bool GainsBlock => true;

    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DynamicVar("Guard", 20), new DynamicVar("Pp", 25), new DynamicVar("Combo", 80), new GrowthBlockVar(12)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await PippiBalance.GainGrowthBlock(choiceContext, cardPlay, DynamicVars.Block.BaseValue);
        if (!PippiBalance.FirstResolution(cardPlay))
            return;
        var guard = (ComboBreakPower)ModelDb.Power<ComboBreakPower>().ToMutable();
        guard.RewardPp = PippiEconomyClaims.TryClaim(this, "ComboBreak") ? DynamicVars["Pp"].IntValue : 0;
        guard.RebuildCombo = DynamicVars["Combo"].IntValue;
        await PowerCmd.Apply(choiceContext, guard, Owner.Creature, DynamicVars["Guard"].IntValue, Owner.Creature, this);
    }

    protected override void OnUpgrade()
    {
        DynamicVars["Guard"].UpgradeValueBy(8);
        DynamicVars["Pp"].UpgradeValueBy(10);
        DynamicVars["Combo"].UpgradeValueBy(40);
    }
}
