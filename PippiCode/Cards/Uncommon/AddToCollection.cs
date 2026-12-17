using Pippi.PippiCode.Character;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using Pippi.PippiCode.Powers;

namespace Pippi.PippiCode.Cards;

public sealed class AddToCollection() : PippiCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> StandardVars => [new DynamicVar("RetainCount", 1)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var selected = (await CardSelectCmd.FromHand(choiceContext, Owner,
            new CardSelectorPrefs(SelectionScreenPrompt, 0, DynamicVars["RetainCount"].IntValue),
            card => card != this, this)).ToArray();
        if (selected.Length == 0)
            return;
        if (Light)
        {
            foreach (var card in selected)
            {
                if (!card.Keywords.Contains(CardKeyword.Retain)) card.AddKeyword(CardKeyword.Retain);
                PippiSkillDisplay.MarkRetained(this, card);
            }
            PippiSkillDisplay.Confirm(this, selected.Length);
            return;
        }
        foreach (var card in selected)
        {
            card.GiveSingleTurnRetain();
            PippiSkillDisplay.MarkRetained(this, card);
        }
        PippiSkillDisplay.Confirm(this, selected.Length);
        if (await PowerCmd.Apply<CollectionPower>(choiceContext, Owner.Creature,
            1, Owner.Creature, this) is { } collection)
            collection.Cards = selected;
    }

    protected override void UpgradeStandard()
    {
        DynamicVars["RetainCount"].UpgradeValueBy(1);
    }
}
