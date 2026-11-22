using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models.Powers;
using Pippi.PippiCode.Powers;

namespace Pippi.PippiCode.Cards;

public sealed class HiddenMod() : PippiModCard(3, CardType.Power, TargetType.Self)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Ethereal];
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromPower<IntangiblePower>()];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (Character.PippiFight.For(Owner.Creature) is { } fight)
            fight.SilverGrade = true;
        await PowerCmd.Apply<HiddenModPower>(choiceContext, Owner.Creature, 1, Owner.Creature, this);
        PlayerCmd.EndTurn(Owner, canBackOut: false);
    }

    protected override void OnUpgrade()
    {
        if (!GeneratedByModForm)
            RemoveKeyword(CardKeyword.Ethereal);
    }
}
