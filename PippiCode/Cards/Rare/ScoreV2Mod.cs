using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using Pippi.PippiCode.Powers;

namespace Pippi.PippiCode.Cards;

public sealed class ScoreV2Mod() : PippiModCard(3, CardType.Skill, TargetType.Self)
{
    protected override IEnumerable<CardKeyword> StandardKeywords => [CardKeyword.Ethereal, Delete];
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromKeyword(CardKeyword.Exhaust)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        // Exhaust can draw cards or move other cards. Each play only takes its starting hand.
        if (Light)
            await Character.ChartRules.For(Owner).Burn(context, this, many: true);
        else
        {
            var hand = Owner.PlayerCombatState!.Hand;
            foreach (var card in hand.Cards.ToArray())
                if (card != this && card.Pile == hand)
                    await CardCmd.Exhaust(context, card);
        }

        await PowerCmd.Apply<ScoreV2Power>(context, Owner.Creature, 1, Owner.Creature, this);
    }

    protected override void UpgradeStandard() => RemovePrintedKeyword(CardKeyword.Ethereal);
}
