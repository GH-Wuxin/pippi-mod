using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;

namespace Pippi.PippiCode.Cards;

public sealed class DeleteBeatmap() : PippiCard(1, CardType.Skill, CardRarity.Common, TargetType.Self)
{
    public override bool GainsBlock => true;
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new CardsVar(2), new DynamicVar("ExhaustCount", 1), new BlockVar(5, ValueProp.Move)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await CardPileCmd.Draw(choiceContext, DynamicVars.Cards.BaseValue, Owner);
        var prefs = new CardSelectorPrefs(SelectionScreenPrompt, 0, DynamicVars["ExhaustCount"].IntValue);
        int exhausted = await ExhaustFromHand(choiceContext, prefs);
        for (int index = 0; index < exhausted; index++)
            await CreatureCmd.GainBlock(Owner.Creature, DynamicVars.Block, cardPlay, fast: index > 0);
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Cards.UpgradeValueBy(1);
        DynamicVars["ExhaustCount"].UpgradeValueBy(1);
        DynamicVars.Block.UpgradeValueBy(2);
    }
}
