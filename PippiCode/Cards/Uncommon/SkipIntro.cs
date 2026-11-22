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
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromPower<ComboPower>()];

    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        bool free = CurrentCombo >= 100;
        var attack = (await CardSelectCmd.FromCombatPile(choiceContext, PileType.Draw.GetPile(Owner), Owner,
            new CardSelectorPrefs(SelectionScreenPrompt, 1), card => card.Type == CardType.Attack)).FirstOrDefault();
        if (attack is null)
            return;
        var moved = await CardPileCmd.Add(attack, PileType.Hand);
        if (free && moved.success)
        {
            if (attack.EnergyCost.CostsX)
                PippiFight.For(Owner.Creature)?.FreeXThisTurn.Add(attack);
            else
                attack.EnergyCost.SetThisTurn(0);
            attack.SetStarCostThisTurn(0);
        }
    }

    protected override void OnUpgrade() => EnergyCost.UpgradeBy(-1);
}
