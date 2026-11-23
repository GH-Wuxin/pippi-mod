using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models.Powers;
using Pippi.PippiCode.Powers;
using Pippi.PippiCode.Character;

namespace Pippi.PippiCode.Cards;

public sealed class HiddenMod() : PippiModCard(2, CardType.Power, TargetType.Self)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Ethereal];
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromPower<IntangiblePower>()];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (!PippiBalance.FirstResolution(cardPlay))
            return;
        if (Character.PippiFight.For(Owner.Creature) is { } fight)
            fight.SilverGrade = true;
        var state = RareCombatState.For(Owner);
        bool first = state.HiddenStartedOn is null;
        if (first)
            state.HiddenStartedOn = Owner.PlayerCombatState!.TurnNumber;
        await PowerCmd.Apply<HiddenModPower>(choiceContext, Owner.Creature, 1, Owner.Creature, this);
        if (first)
        {
            state.HiddenLastGrant = Owner.PlayerCombatState!.TurnNumber;
            await PowerCmd.Apply<IntangiblePower>(choiceContext, Owner.Creature, 1, Owner.Creature, this);
        }
    }

    protected override void OnUpgrade()
    {
        if (!GeneratedByModForm)
            RemoveKeyword(CardKeyword.Ethereal);
    }
}
