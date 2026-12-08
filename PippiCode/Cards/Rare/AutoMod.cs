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

public sealed class AutoMod() : PippiModCard(5, CardType.Skill, TargetType.Self)
{
    protected override IEnumerable<CardKeyword> StandardKeywords => [Delete, CardKeyword.Ethereal];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        var cards = Light ? PileType.Draw.GetPile(Owner).Cards.Take(DynamicVars.Cards.IntValue).ToArray()
            : CardPile.GetCards(Owner, PileType.Hand, PileType.Draw, PileType.Discard, PileType.Exhaust).ToArray();
        using var queue = RareAutoQueue.Start(play, cards, cards.Length);
        if (queue is null)
            return;
        await PippiSkillDisplay.PrimeAuto(play);
        foreach (var card in cards)
        {
            if (CombatManager.Instance.IsOverOrEnding || Owner.Creature.IsDead)
                break;
            if (Light && card.Pile?.Type != PileType.Draw) continue;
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
