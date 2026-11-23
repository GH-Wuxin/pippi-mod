using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;
using Pippi.PippiCode.Character;
using Pippi.PippiCode.Powers;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;

namespace Pippi.PippiCode.Cards;

public sealed class SaveMe() : BeatmapCard(0, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    public override bool GainsBlock => true;

    protected override IEnumerable<CardKeyword> AdditionalKeywords => [CardKeyword.Retain, CardKeyword.Exhaust];
    protected override IEnumerable<DynamicVar> CanonicalVars => [new GrowthBlockVar(20), new CardsVar(2)];

    protected override async Task PlayBeatmap(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await PippiBalance.GainGrowthBlock(choiceContext, cardPlay, DynamicVars.Block.BaseValue);
        if (PippiBalance.FirstResolution(cardPlay))
            await CardPileCmd.Draw(choiceContext, DynamicVars.Cards.IntValue, Owner);
    }



    protected override void OnUpgrade()
    {
        DynamicVars.Block.UpgradeValueBy(10);
    }
}
