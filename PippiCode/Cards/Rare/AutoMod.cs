using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;

namespace Pippi.PippiCode.Cards;

public sealed class AutoMod() : PippiModCard(4, CardType.Skill, TargetType.Self)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

    protected override Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay) =>
        CardPileCmd.AutoPlayFromDrawPile(choiceContext, Owner, PileType.Draw.GetPile(Owner).Cards.Count,
            CardPilePosition.Top, forceExhaust: false);

    protected override void OnUpgrade()
    {
        if (!GeneratedByModForm)
            RemoveKeyword(CardKeyword.Exhaust);
    }
}
