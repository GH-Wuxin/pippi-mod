using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Hooks;
using Pippi.PippiCode.Powers;
using MegaCrit.Sts2.Core.Models;

namespace Pippi.PippiCode.Cards;

public sealed class RelaxMod() : PippiModCard(3, CardType.Skill, TargetType.Self)
{
    protected override IEnumerable<CardKeyword> StandardKeywords => [CardKeyword.Exhaust];
    protected override IEnumerable<DynamicVar> StandardVars => [new CardsVar(3)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        int count = DynamicVars.Cards.IntValue;
        var hand = PileType.Hand.GetPile(Owner);
        var cards = hand.Cards.ToArray();
        using var queue = RareAutoQueue.Start(play, cards, count);
        if (queue is null)
            return;
        foreach (var card in cards)
        {
            if (count == 0 || CombatManager.Instance.IsOverOrEnding || Owner.Creature.IsDead)
                break;
            if (card.Pile == hand && await queue.Play(card, () => CardCmd.AutoPlay(context, card, null)))
                count--;
        }
    }

    protected override void UpgradeStandard() => DynamicVars.Cards.UpgradeValueBy(2);
}
