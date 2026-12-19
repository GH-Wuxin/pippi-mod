using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;

namespace Pippi.PippiCode.Cards;

public sealed class PracticeLoop() : PippiCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    protected override IEnumerable<CardKeyword> StandardKeywords => [CardKeyword.Exhaust];
    protected override IEnumerable<DynamicVar> StandardVars => [new CardsVar(5)];

    protected override Task OnPlay(PlayerChoiceContext context, CardPlay play) =>
        Light ? Character.ChartRules.For(play.Player).Play(context, play) : PlayStandard(context, play);

    private async Task PlayStandard(PlayerChoiceContext context, CardPlay play)
    {
        var discard = PileType.Hand.GetPile(Owner).Cards
            .Where(card => card != this && !card.ShouldRetainThisTurn).ToArray();
        if (discard.Length > 0)
            await CardCmd.DiscardAndDraw(context, discard, DynamicVars.Cards.IntValue);
        else
            await CardPileCmd.Draw(context, DynamicVars.Cards.IntValue, Owner);
    }

    protected override void UpgradeStandard() => DynamicVars.Cards.UpgradeValueBy(1);
}
