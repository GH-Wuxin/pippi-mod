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

    protected override IEnumerable<IHoverTip> ExtraHoverTips => Revised
        ? Owner.Deck.Cards.Where(card => ChordLink.Slot(card) > 0)
            .OrderBy(ChordLink.Slot)
            .Select(card => (IHoverTip)new CardHoverTip(card))
            .Prepend(new HoverTip(new LocString("enchantments", "PIPPI-CHORD_LINK.title"),
                new LocString("enchantments", "PIPPI-CHORD_LINK.description")))
        : [];

    public override bool IsAllowedAtNeow(Player player) =>
        base.IsAllowedAtNeow(player) && (LightHandLimit.Enabled(player)
            ? player.Deck.Cards.Count(ChordLink.CanBind) >= 2 : player.Creature.MaxHp > 6 &&
            player.Deck.Cards.Count(card => card.IsUpgradable) >= 2);

    public override async Task AfterObtained()
    {
        if (Revised && Owner.Deck.Cards.Count(ChordLink.CanBind) < 2) return;
        var pair = (Revised
            ? await CardSelectCmd.FromDeckGeneric(Owner, new(new LocString("relics", Id.Entry + ".pairPrompt"), 2), ChordLink.CanBind)
            : await CardSelectCmd.FromDeckForUpgrade(Owner, Choose(2, 2))).ToArray();
        if (pair.Length != 2 || pair[0] == pair[1])
            return;

        if (Revised)
        {
            if (pair.Any(card => !Owner.Deck.Cards.Contains(card) || !ChordLink.CanBind(card))) return;
            for (int i = 0; i < pair.Length; i++)
                CardCmd.Enchant<ChordLink>(pair[i], i + 1);
            return;
        }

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
