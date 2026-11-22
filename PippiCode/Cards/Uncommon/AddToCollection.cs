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

    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new BlockVar(11, ValueProp.Move), new DynamicVar("Bpm", 40)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await CreatureCmd.GainBlock(Owner.Creature, DynamicVars.Block, cardPlay);
        var selected = (await CardSelectCmd.FromHand(choiceContext, Owner, new CardSelectorPrefs(SelectionScreenPrompt, 1),
            card => card != this, this)).FirstOrDefault();
        if (selected is null)
            return;
        selected.GiveSingleTurnRetain();
        if (await PowerCmd.Apply<CollectionPower>(choiceContext, Owner.Creature, DynamicVars["Bpm"].IntValue, Owner.Creature, this) is { } collection)
            collection.Card = selected;
    }

    protected override void OnUpgrade() => DynamicVars["Bpm"].UpgradeValueBy(20);
}
