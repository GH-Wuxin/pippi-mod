using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;

namespace Pippi.PippiCode.Cards;

public sealed class Stack() : PippiCard(1, CardType.Skill, CardRarity.Common, TargetType.Self)
{
    public override bool GainsBlock => true;
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new BlockVar(2, ValueProp.Move), new DynamicVar("Times", 3)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        for (int hit = 0; hit < DynamicVars["Times"].IntValue; hit++)
            await CreatureCmd.GainBlock(Owner.Creature, DynamicVars.Block, cardPlay, fast: hit > 0);
    }

    protected override void OnUpgrade() => DynamicVars["Times"].UpgradeValueBy(1);
}
