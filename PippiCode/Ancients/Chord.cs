using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.CommonUi;

namespace Pippi.PippiCode.Ancients;

public sealed class Chord : TwinRelic
{
    private int _lastTriggeredTurn = -1;

    public override bool HasUponPickupEffect => true;

    // Legacy copies keep their ChordLink enchantments.

    public override bool IsAllowedAtNeow(Player player) =>
        base.IsAllowedAtNeow(player) && (LightHandLimit.Enabled(player)
            ? player.Creature.CurrentHp > 16 && player.Deck.Cards.Any(c => (c is Cards.Combo or Cards.HandSpeed) && c.IsUpgradable) : player.Creature.MaxHp > 6 &&
            player.Deck.Cards.Count(card => card.IsUpgradable) >= 2);

    public override async Task AfterObtained()
    {
        if (Revised)
        {
            await LoseHp(16);
            CardCmd.Upgrade(Owner.Deck.Cards.Where(c => (c is Cards.Combo or Cards.HandSpeed) && c.IsUpgradable).ToArray(),
                CardPreviewStyle.EventLayout);
            return;
        }
        var pair = (await CardSelectCmd.FromDeckForUpgrade(Owner, Choose(2, 2))).ToArray();
        if (pair.Length != 2 || pair[0] == pair[1]) return;
        await CreatureCmd.LoseMaxHp(new ThrowingPlayerChoiceContext(), Owner.Creature, 6, null);
        for (int i = 0; i < pair.Length; i++)
            TwinDeckMarks.PairSlot[pair[i]] = i + 1;
        CardCmd.Upgrade(pair, CardPreviewStyle.EventLayout);
    }

    public override Task BeforeCombatStart()
    {
        _lastTriggeredTurn = -1;
        return Task.CompletedTask;
    }

    public override async Task AfterCardDrawn(PlayerChoiceContext context, CardModel card, bool fromHandDraw)
    {
        if (card.Owner != Owner || Owner.Creature.IsDead ||
            (!Revised && (Light ? _lastTriggeredTurn >= 0 : _lastTriggeredTurn == Turn)) ||
            PileType.Hand.GetPile(Owner).Cards.Count >= LightHandLimit.For(Owner) ||
            card.DeckVersion is not { } deckCard || ChordLink.Slot(deckCard) == 0 ||
            (Revised && deckCard.Enchantment is ChordLink && card.Enchantment is not ChordLink))
            return;

        int otherSlot = 3 - ChordLink.Slot(deckCard);
        var other = PileType.Draw.GetPile(Owner).Cards.FirstOrDefault(candidate =>
            candidate.DeckVersion is { } original && ChordLink.Slot(original) == otherSlot &&
            (!Revised || original.Enchantment is not ChordLink || candidate.Enchantment is ChordLink));
        if (other is null)
            return;

        var combat = Owner.Creature.CombatState!;
        if (Revised && !Hook.ShouldDraw(combat, Owner, false, out var blocker))
        {
            if (blocker != null) await Hook.AfterPreventingDraw(combat, blocker);
            return;
        }
        var added = await CardPileCmd.Add(other, PileType.Hand);
        if (!added.success || !PileType.Hand.GetPile(Owner).Cards.Contains(added.cardAdded))
            return;

        if (Revised)
            await YuzuDraw.TargetedCardDrawn(context, combat, added.cardAdded);
        _lastTriggeredTurn = Turn;
        if (!Light)
            added.cardAdded.EnergyCost.SetThisTurn(0);
        Flash();
    }
}
