using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;
using Pippi.PippiCode.Powers;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using Pippi.PippiCode.Character;

namespace Pippi.PippiCode.Cards;

public sealed class SkipIntro() : PippiCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        Light ? [] : [HoverTipFactory.FromPower<ComboPower>()];

    protected override IEnumerable<CardKeyword> StandardKeywords => [Delete];

    protected override Task OnPlay(PlayerChoiceContext context, CardPlay play) =>
        Light ? Character.ChartRules.For(play.Player).Play(context, play) : PlayStandard(context, play);

    private async Task PlayStandard(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        bool free = CurrentCombo >= 100;
        var candidates = PileType.Draw.GetPile(Owner).Cards.Where(card => card.Type == CardType.Attack).ToArray();
        if (candidates.Length == 0)
            return;
        var selected = (await CardSelectCmd.FromSimpleGrid(choiceContext, candidates, Owner,
            new CardSelectorPrefs(SelectionScreenPrompt, 1))).FirstOrDefault();
        if (selected is null)
            return;
        var moved = await CardPileCmd.Add(selected, PileType.Hand);
        if (free && moved.success)
        {
            if (Light) PippiBalance.GrantNextPlayDiscount(moved.cardAdded, 1);
            else PippiBalance.GrantNextPlayFree(moved.cardAdded);
            PippiAttackAccents.ShowCostTurn(moved.cardAdded);
        }
    }

    protected override void UpgradeStandard() => EnergyCost.UpgradeBy(-1);
}
