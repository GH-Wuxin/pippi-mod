using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;

namespace Pippi.PippiCode.Cards;

public sealed class PracticeLoop() : PippiCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    protected override IEnumerable<CardKeyword> StandardKeywords => [CardKeyword.Exhaust];
    protected override IEnumerable<DynamicVar> StandardVars => [new CardsVar(2)];

    protected override Task OnPlay(PlayerChoiceContext context, CardPlay play) =>
        Light ? Character.ChartRules.For(play.Player).Play(context, play) : PlayStandard(context, play);

    private async Task PlayStandard(PlayerChoiceContext context, CardPlay play)
    {
        int bonus = DynamicVars.Cards.IntValue;
        // Never discard during an Auto queue or a replay. Snapshot before Sly or
        // any discard-triggered effects can insert other cards into the hand.
        if (PippiBalance.IsManual(play))
        {
            var discard = PileType.Hand.GetPile(Owner).Cards
                .Where(card => card != this && !card.ShouldRetainThisTurn).ToArray();
            if (discard.Length > 0)
            {
                await CardCmd.DiscardAndDraw(context, discard, discard.Length + bonus);
                return;
            }
        }
        // DiscardAndDraw does not draw anything if passed an empty list.
        await CardPileCmd.Draw(context, bonus, Owner);
    }

    protected override void UpgradeStandard() => DynamicVars.Cards.UpgradeValueBy(1);
}
