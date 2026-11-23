using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using Pippi.PippiCode.Powers;
using Pippi.PippiCode.Character;
using Pippi.PippiCode.Difficulty;

namespace Pippi.PippiCode.Cards;

public sealed class AutoMod() : PippiModCard(4, CardType.Skill, TargetType.Self)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];
    protected override IEnumerable<DynamicVar> CanonicalVars => [new CardsVar(15)];

    public override bool ShouldPlay(CardModel card, AutoPlayType autoPlayType) =>
        card != this || autoPlayType == AutoPlayType.None;

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        // Unlike the other queues, Auto moves its whole snapshot to Play in advance.
        // Never take more candidates out of Draw than HD can permit.
        int limit = Math.Min(DynamicVars["Cards"].IntValue, HiddenCombat.Remaining(Owner));
        if (limit <= 0)
            return;
        var draw = PileType.Draw.GetPile(Owner);
        var snapshot = draw.Cards.DistinctBy(PippiBalance.OriginalCard)
            .Take(limit).ToArray();
        using var queue = RareAutoQueue.Start(cardPlay, snapshot, limit);
        if (queue is null)
            return;
        // Reserve the chosen cards before resolving any of them, as the native draw-pile autoplay does.
        // A draw effect in the first card cannot steal later cards from this fixed queue or refill it.
        foreach (var card in snapshot)
            if (card.Pile == draw)
                await CardPileCmd.Add(card, PileType.Play);
        int played = 0;
        foreach (var card in snapshot)
        {
            if (played >= limit || CombatManager.Instance.IsOverOrEnding || Owner.Creature.IsDead)
                break;
            // Recheck native legality inside AutoPlay at execution time; Combo gates can change earlier in the queue.
            // Native AutoPlay also moves newly blocked/unplayable cards out of Play instead of stranding them there.
            if (card.Pile?.Type != PileType.Play)
                continue;
            if (await queue.Play(card, () => CardCmd.AutoPlay(choiceContext, card, null)))
                played++;
        }
    }

    protected override void OnUpgrade() => DynamicVars["Cards"].UpgradeValueBy(5);
}
