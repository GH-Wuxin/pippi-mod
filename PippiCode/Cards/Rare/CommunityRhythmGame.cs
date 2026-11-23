using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Factories;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using Pippi.PippiCode.Character;
using Pippi.PippiCode.Powers;

namespace Pippi.PippiCode.Cards;

public sealed class CommunityRhythmGame() : PippiCard(1, CardType.Skill, CardRarity.Rare, TargetType.Self)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (!PippiBalance.FirstResolution(cardPlay))
            return;
        var ownPool = Owner.Character.CardPool.Id;
        // The raw model registry also contains Deprived, whose cards are only valid in test mode.
        var pool = ModelDb.AllCharacterCardPools.Where(other => other.Id != ownPool)
            .SelectMany(other => other.GetUnlockedCards(Owner.UnlockState, Owner.RunState.CardMultiplayerConstraint))
            .Where(card => card.Rarity == CardRarity.Rare && card.Type == CardType.Power && card.Pool.Id != ownPool)
            .DistinctBy(card => card.Id)
            .OrderBy(card => card.Id.Entry, StringComparer.Ordinal);
        var choices = CardFactory.GetDistinctForCombat(Owner, pool, 5, Owner.RunState.Rng.CombatCardGeneration).ToList();
        if (choices.Count == 0)
            return;
        if (IsUpgraded)
            foreach (var card in choices)
                CardCmd.Upgrade(card);
        var picked = (await CardSelectCmd.FromSimpleGrid(choiceContext, choices, Owner,
            new CardSelectorPrefs(SelectionScreenPrompt, 1))).FirstOrDefault();
        if (picked is null)
            return;
        var moved = await CardPileCmd.AddGeneratedCardToCombat(picked, PileType.Hand, Owner);
        if (moved.success)
        {
            using var queue = RareAutoQueue.Start(cardPlay, [moved.cardAdded], 1);
            if (queue is not null)
                await queue.Play(moved.cardAdded, () => CardCmd.AutoPlay(choiceContext, moved.cardAdded, null));
        }
    }
}
