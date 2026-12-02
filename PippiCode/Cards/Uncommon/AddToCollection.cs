using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using Pippi.PippiCode.Character;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;
using Pippi.PippiCode.Powers;

namespace Pippi.PippiCode.Cards;

public sealed class AddToCollection() : PippiCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromPower<BpmPower>()];

    public override bool GainsBlock => true;

    protected override IEnumerable<DynamicVar> StandardVars =>
        [new GrowthBlockVar(14), new DynamicVar("Bpm", 40), new DynamicVar("RetainCount", 1)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await PippiBalance.GainGrowthBlock(choiceContext, cardPlay, DynamicVars.Block.BaseValue);
        var selected = (await CardSelectCmd.FromHand(choiceContext, Owner,
            new CardSelectorPrefs(SelectionScreenPrompt, 0, DynamicVars["RetainCount"].IntValue),
            card => card != this, this)).ToArray();
        if (selected.Length == 0)
            return;
        foreach (var card in selected)
        {
            card.GiveSingleTurnRetain();
            PippiSkillDisplay.MarkRetained(this, card);
        }
        PippiSkillDisplay.Confirm(this, selected.Length);
        if (await PowerCmd.Apply<CollectionPower>(choiceContext, Owner.Creature,
            DynamicVars["Bpm"].IntValue, Owner.Creature, this) is { } collection)
            collection.Cards = selected;
    }

    protected override void UpgradeStandard()
    {
        DynamicVars.Block.UpgradeValueBy(4);
        DynamicVars["Bpm"].UpgradeValueBy(20);
        DynamicVars["RetainCount"].UpgradeValueBy(1);
    }
}
