using MegaCrit.Sts2.Core.CardSelection;
using Pippi.PippiCode.Character;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Potions;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;

namespace Pippi.PippiCode.Potions;

public sealed class OsuDirect : PippiPotion
{
    public override PotionRarity Rarity => PotionRarity.Rare;
    public override bool PassesCustomUsabilityCheck => base.PassesCustomUsabilityCheck &&
        (!IsMutable || Owner is null || Owner.Deck.Cards.Count > 0);

    protected override async Task Drink(PlayerChoiceContext context, ICombatState combat)
    {
        // Native synchronized grid uses indices; preserve the permanent deck's order.
        // An exhausted or deleted combat instance is deliberately irrelevant here.
        var source = (await CardSelectCmd.FromSimpleGrid(context, Owner.Deck.Cards, Owner,
            new CardSelectorPrefs(SelectionScreenPrompt, 1))).SingleOrDefault();
        if (source is null || !Owner.Deck.Cards.Contains(source) || Owner.Creature.CombatState != combat)
            return;

        // Clone the run card into this combat without linking DeckVersion: the
        // generated copy must never purge or permanently upgrade the original.
        bool light=LightMode.For(Owner);
        for (int i=0;i<(light?1:2);i++)
        {
            var copy=combat.CloneCard(source);
            if (!light)
            {
                if(copy.IsUpgradable) CardCmd.Upgrade(copy);
                if(!copy.EnergyCost.CostsX) copy.EnergyCost.SetThisCombat(0);
            }
            await CardPileCmd.AddGeneratedCardToCombat(copy,PileType.Hand,Owner);
        }
    }
}
