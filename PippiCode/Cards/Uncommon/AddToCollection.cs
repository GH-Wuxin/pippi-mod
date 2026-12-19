using Pippi.PippiCode.Character;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;

namespace Pippi.PippiCode.Cards;

public sealed class AddToCollection() : PippiCard(0, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    protected override IEnumerable<CardKeyword> StandardKeywords => [CardKeyword.Exhaust];
    protected override IEnumerable<DynamicVar> StandardVars => [new DynamicVar("RetainCount", 1)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var selected = (await CardSelectCmd.FromHand(choiceContext, Owner,
            new CardSelectorPrefs(SelectionScreenPrompt, 0, DynamicVars["RetainCount"].IntValue),
            card => card != this, this)).ToArray();
        if (selected.Length == 0)
            return;
        foreach (var card in selected)
        {
            if (!card.Keywords.Contains(CardKeyword.Retain)) card.AddKeyword(CardKeyword.Retain);
            PippiSkillDisplay.MarkRetained(this, card);
        }
        PippiSkillDisplay.Confirm(this, selected.Length);
    }

    protected override void UpgradeStandard()
    {
        DynamicVars["RetainCount"].UpgradeValueBy(1);
    }
}
