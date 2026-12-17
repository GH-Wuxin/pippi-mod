using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Hooks;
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

    public override bool IsAllowedAtNeow(Player player) =>
        base.IsAllowedAtNeow(player) && (LightHandLimit.Enabled(player)
            ? player.Deck.Cards.Count >= 2 : player.Creature.MaxHp > 6 &&
            player.Deck.Cards.Count(card => card.IsUpgradable) >= 2);

    public override async Task AfterObtained()
    {
        var pair = (Revised
            ? await CardSelectCmd.FromDeckGeneric(Owner, new(new LocString("relics", Id.Entry + ".pairPrompt"), 2))
            : await CardSelectCmd.FromDeckForUpgrade(Owner, Choose(2, 2))).ToArray();
        if (pair.Length != 2)
            return;

        if (!Revised) await CreatureCmd.LoseMaxHp(new ThrowingPlayerChoiceContext(), Owner.Creature, 6, null);
        for (int i = 0; i < pair.Length; i++)
            TwinDeckMarks.PairSlot[pair[i]] = i + 1;
        if (!Revised) CardCmd.Upgrade(pair, CardPreviewStyle.EventLayout);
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
            card.DeckVersion is not { } deckCard || TwinDeckMarks.PairSlot[deckCard] == 0)
            return;

        int otherSlot = 3 - TwinDeckMarks.PairSlot[deckCard];
        var other = PileType.Draw.GetPile(Owner).Cards.FirstOrDefault(candidate =>
            candidate.DeckVersion is { } original && TwinDeckMarks.PairSlot[original] == otherSlot);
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
        {
            CombatManager.Instance.History.CardDrawn(combat, other, false);
            await Hook.AfterCardDrawn(combat, context, other, false);
            other.InvokeDrawn();
        }
        _lastTriggeredTurn = Turn;
        if (!Light)
            added.cardAdded.EnergyCost.SetThisTurn(0);
        Flash();
    }
}
