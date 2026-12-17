using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;
using Pippi.PippiCode.Character;
using Pippi.PippiCode.Powers;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;

namespace Pippi.PippiCode.Cards;

public sealed class SongSelect() : PippiCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    protected override IEnumerable<CardKeyword> StandardKeywords => [Delete];

    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        Light ? [] : [HoverTipFactory.FromPower<BpmPower>()];

    protected override IEnumerable<DynamicVar> StandardVars =>
        [new DynamicVar("Bpm", 20)];

    protected override Task OnPlay(PlayerChoiceContext context, CardPlay play) =>
        Light ? Character.ChartRules.For(play.Player).Play(context, play) : PlayStandard(context, play);

    private async Task PlayStandard(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await GainBpm(choiceContext, DynamicVars["Bpm"].IntValue);
        var candidates = PileType.Draw.GetPile(Owner).Cards.Concat(PileType.Discard.GetPile(Owner).Cards)
            .Where(card => card != this && card.Type == CardType.Skill).ToArray();
        if (candidates.Length == 0)
            return;
        var selected = (await CardSelectCmd.FromSimpleGrid(choiceContext, candidates, Owner,
            new CardSelectorPrefs(SelectionScreenPrompt, 1))).FirstOrDefault();
        if (selected is null)
            return;
        await CardPileCmd.Add(selected, PileType.Hand);
    }

    protected override void UpgradeStandard()
    {
        DynamicVars["Bpm"].UpgradeValueBy(10);
    }
}
