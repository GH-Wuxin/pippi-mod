using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using Pippi.PippiCode.Powers;

namespace Pippi.PippiCode.Cards;

public sealed class ComboBreak() : PippiCard(1, CardType.Power, CardRarity.Uncommon, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DynamicVar("Guard", 14), new DynamicVar("Pp", 25)];

    protected override Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var guard = (ComboBreakPower)ModelDb.Power<ComboBreakPower>().ToMutable();
        guard.RewardPp = DynamicVars["Pp"].IntValue;
        return PowerCmd.Apply(choiceContext, guard, Owner.Creature, DynamicVars["Guard"].IntValue, Owner.Creature, this);
    }

    protected override void OnUpgrade()
    {
        DynamicVars["Guard"].UpgradeValueBy(6);
        DynamicVars["Pp"].UpgradeValueBy(10);
    }
}
