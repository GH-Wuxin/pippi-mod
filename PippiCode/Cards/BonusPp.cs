using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using Pippi.PippiCode.Powers;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;
using Pippi.PippiCode.Character;

namespace Pippi.PippiCode.Cards;

public sealed class BonusPp() : PippiCard(1, CardType.Skill, CardRarity.Common, TargetType.Self)
{
    public override bool GainsBlock => true;
    protected override IEnumerable<DynamicVar> StandardVars =>
        [new GrowthBlockVar(12), new CardsVar(1), new DynamicVar("Pp", 12)];

    protected override Task OnPlay(PlayerChoiceContext context, CardPlay play) =>
        Light ? Character.ChartRules.For(play.Player).Play(context, play) : PlayStandard(context, play);

    private async Task PlayStandard(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await PippiBalance.GainGrowthBlock(choiceContext, cardPlay, DynamicVars.Block.BaseValue);
        if (PippiFight.For(Owner.Creature)?.RecordBonusPp(DynamicVars["Pp"].IntValue) == true)
            PippiSkillDisplay.ConfirmPayout(this);
        await CardPileCmd.Draw(choiceContext, DynamicVars.Cards.BaseValue, Owner);
    }

    protected override void UpgradeStandard()
    {
        DynamicVars.Block.UpgradeValueBy(4);
        DynamicVars["Pp"].UpgradeValueBy(6);
    }
}
