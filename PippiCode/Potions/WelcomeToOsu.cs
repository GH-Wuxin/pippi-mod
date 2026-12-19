using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Potions;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using Pippi.PippiCode.Cards;
using Pippi.PippiCode.Character;

namespace Pippi.PippiCode.Potions;

public sealed class WelcomeToOsu : PippiPotion
{
    public override PotionRarity Rarity => PotionRarity.Uncommon;
    protected override IEnumerable<DynamicVar> CanonicalVars => [new CardsVar(2)];
    public override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromCard<NewBeginnings>(upgrade: true)];

    protected override async Task Drink(PlayerChoiceContext context, ICombatState combat)
    {
        var cards = new CardModel[DynamicVars.Cards.IntValue];
        for (int i = 0; i < cards.Length; i++)
        {
            cards[i] = combat.CreateCard<NewBeginnings>(Owner);
            CardCmd.Upgrade(cards[i]);
        }
        await CardPileCmd.AddGeneratedCardsToCombat(cards, PileType.Hand, Owner);
        if (!LightMode.For(Owner))
        {
            // Use native plays: no free queue extending itself with newly created cards.
            foreach(var c in cards)
                if (c.Pile?.Type==PileType.Hand && !CombatManager.Instance.IsOverOrEnding)
                    await CardCmd.AutoPlay(context,c,null);
        }
    }
}
