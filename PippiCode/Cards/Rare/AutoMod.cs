using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using Pippi.PippiCode.Powers;
using Pippi.PippiCode.Character;

namespace Pippi.PippiCode.Cards;

public sealed class AutoMod() : PippiModCard(5, CardType.Skill, TargetType.Self)
{
    protected override IEnumerable<CardKeyword> StandardKeywords => [Delete, CardKeyword.Ethereal];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        // Rank permanent cards before making copies. Stable ties use deck order.
        // A native dupe vanishes after play and has no link to the run's DeckVersion.
        var cards = Light ? Owner.Deck.Cards
            .Where(c => c is not AutoMod && !c.Keywords.Contains(CardKeyword.Unplayable))
            .OrderByDescending(c => c.EnergyCost.CostsX ? 0 : c.EnergyCost.GetWithModifiers(CostModifiers.None))
            .Take(DynamicVars.Cards.IntValue)
            .Select(c => Owner.Creature.CombatState!.CloneCard(c).CreateDupe(Owner))
            .ToArray()
            : CardPile.GetCards(Owner, PileType.Hand, PileType.Draw, PileType.Discard, PileType.Exhaust).ToArray();
        using var queue = RareAutoQueue.Start(play, cards, cards.Length);
        if (queue is null)
            return;
        await PippiSkillDisplay.PrimeAuto(play);
        foreach (var card in cards)
        {
            if (CombatManager.Instance.IsOverOrEnding || Owner.Creature.IsDead)
                break;
            Task Play() => CardCmd.AutoPlay(context, card, null);
            await queue.Play(card, () => Act4.PpyBanter.For(Owner.Creature)?.FromAuto(card, Play) ?? Play());
        }
    }

    protected override void UpgradeStandard()
    {
        if (!GeneratedByModForm)
            RemoveKeyword(CardKeyword.Ethereal);
    }
}
