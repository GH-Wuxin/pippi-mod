using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using Pippi.PippiCode.Character;
using Pippi.PippiCode.Powers;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;

namespace Pippi.PippiCode.Cards;

public sealed class DeleteBeatmap() : PippiCard(1, CardType.Skill, CardRarity.Common, TargetType.Self)
{
    public override bool GainsBlock => !Light;
    protected override IEnumerable<DynamicVar> StandardVars =>
        [new CardsVar(2), new DynamicVar("ExhaustCount", 1), new GrowthBlockVar(8)];

    protected override Task OnPlay(PlayerChoiceContext context, CardPlay play) =>
        Light ? Character.ChartRules.For(play.Player).Play(context, play) : PlayStandard(context, play);

    private async Task PlayStandard(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await PippiBalance.GainGrowthBlock(choiceContext, cardPlay, DynamicVars.Block.BaseValue);
        var prefs = new CardSelectorPrefs(SelectionScreenPrompt, 0, DynamicVars["ExhaustCount"].IntValue);
        await ExhaustFromHand(choiceContext, prefs, static card => PippiSkillDisplay.TrackExhaust(card, SkillStyle.DeleteBeatmap));
        await CardPileCmd.Draw(choiceContext, DynamicVars.Cards.BaseValue, Owner);
    }

    protected override void UpgradeStandard()
    {
        DynamicVars.Cards.UpgradeValueBy(1);
        DynamicVars["ExhaustCount"].UpgradeValueBy(1);
        DynamicVars.Block.UpgradeValueBy(4);
    }
}
