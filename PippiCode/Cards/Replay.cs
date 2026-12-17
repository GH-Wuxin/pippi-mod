using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;
using Pippi.PippiCode.Character;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using Pippi.PippiCode.Powers;

namespace Pippi.PippiCode.Cards;

public sealed class Replay() : PippiCard(1, CardType.Skill, CardRarity.Common, TargetType.Self)
{
    protected override IEnumerable<CardKeyword> StandardKeywords => [Delete];

    protected override IEnumerable<DynamicVar> StandardVars => [new DynamicVar("Bpm", 15)];
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        Light ? [] : [HoverTipFactory.FromPower<BpmPower>()];

    protected override Task OnPlay(PlayerChoiceContext context, CardPlay play) =>
        Light ? Character.ChartRules.For(play.Player).Play(context, play) : PlayStandard(context, play);

    private async Task PlayStandard(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await GainBpm(choiceContext, DynamicVars["Bpm"].IntValue);
        var skills = PileType.Discard.GetPile(Owner).Cards.Where(card => card.Type == CardType.Skill && card != this).ToArray();
        if (skills.Length == 0)
            return;
        var selected = (await CardSelectCmd.FromSimpleGrid(choiceContext, skills, Owner,
            new CardSelectorPrefs(SelectionScreenPrompt, 1))).FirstOrDefault();
        if (selected is null)
            return;
        var moved = await CardPileCmd.Add(selected, PileType.Hand);
        if (!Light && IsUpgraded && moved.success)
        {
            PippiBalance.GrantNextPlayDiscount(moved.cardAdded, 1);
            PippiAttackAccents.ShowCostTurn(moved.cardAdded);
        }
    }

    protected override void UpgradeStandard() => DynamicVars["Bpm"].UpgradeValueBy(10);
}
