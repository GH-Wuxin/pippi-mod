using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Rewards;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.ValueProps;
using Pippi.PippiCode.Character;
using Pippi.PippiCode.Relics;

namespace Pippi.PippiCode.Ancients;

public abstract class YuzuRelic : PippiRelic
{
    public override RelicRarity Rarity => RelicRarity.Ancient;
    protected bool Light => LightMode.For(Owner);
    protected int Turn => Owner.PlayerCombatState?.TurnNumber ?? 0;

    protected bool DuringOwnerTurn => Turn > 0 && Owner.Creature.IsAlive &&
        Owner.Creature.CombatState?.CurrentSide == CombatSide.Player && !CombatManager.Instance.IsOverOrEnding;

    protected CardSelectorPrefs ChooseAtMost(int count) =>
        new(SelectionScreenPrompt, 0, count) { Cancelable = true, RequireManualConfirmation = true };
}

public sealed class CatcherPlatter : YuzuRelic
{
    public override async Task AfterPlayerTurnStart(PlayerChoiceContext context, Player player)
    {
        if (player != Owner || Turn != 1 || !DuringOwnerTurn)
            return;

        var draw = PileType.Draw.GetPile(player);
        var hand = PileType.Hand.GetPile(player);
        var candidates = draw.Cards.ToArray();
        int count = Math.Min(Light ? 1 : 3, Math.Min(candidates.Length, CardPile.MaxCardsInHand - hand.Cards.Count));
        if (count <= 0)
            return;

        Flash();
        var selected = await CardSelectCmd.FromSimpleGrid(context, candidates, player, ChooseAtMost(count));
        foreach (var card in selected)
        {
            if (hand.Cards.Count >= CardPile.MaxCardsInHand || !DuringOwnerTurn)
                break;
            if (card.Pile != draw)
                continue;
            var result = await CardPileCmd.Add(card, hand);
            if (result.success && result.cardAdded.Pile == hand)
                result.cardAdded.SetToFreeThisTurn();
        }
    }
}

public sealed class FreshBox : YuzuRelic
{
    public override bool HasUponPickupEffect => true;

    public override async Task AfterObtained()
    {
        var chosen = await CardSelectCmd.FromDeckGeneric(Owner, ChooseAtMost(Light ? 2 : 3),
            card => !TwinDeckMarks.HasFreshBox(card));
        foreach (var card in chosen)
        {
            TwinDeckMarks.MarkFreshBox(card);
            CardCmd.Preview(card);
        }
    }

    public override Task AfterFlush(PlayerChoiceContext context, Player player,
        IReadOnlyCollection<CardModel> discardedCards, IReadOnlyCollection<CardModel> retainedCards)
    {
        if (player != Owner)
            return Task.CompletedTask;

        bool reduced = false;
        foreach (var card in retainedCards)
        {
            if (!TwinDeckMarks.HasFreshBox(card) && (card.DeckVersion is not { } original || !TwinDeckMarks.HasFreshBox(original)))
                continue;
            if (card.EnergyCost.CostsX || card.EnergyCost.Canonical < 0)
                continue;
            card.EnergyCost.AddThisCombat(Light ? -1 : -2, reduceOnly: true);
            reduced = true;
        }
        if (reduced)
            Flash();
        return Task.CompletedTask;
    }
}

public sealed class Pitting : YuzuRelic
{
    public override bool HasUponPickupEffect => true;

    public override async Task AfterObtained()
    {
        var selected = (await CardSelectCmd.FromDeckForRemoval(Owner, ChooseAtMost(Light ? 3 : 4))).ToArray();
        if (selected.Length > 0)
            await CardPileCmd.RemoveFromDeck(selected);
        await CreatureCmd.GainMaxHp(Owner.Creature, Light ? 6 : 12);
    }
}

public sealed class Hyperdash : YuzuRelic
{
    private int _turn;
    private int _draws;

    public override bool ShowCounter => IsMutable && CombatManager.Instance.IsInProgress;
    public override int DisplayAmount => _draws;

    public override Task BeforeCombatStart()
    {
        _turn = -1;
        _draws = 0;
        InvokeDisplayAmountChanged();
        return Task.CompletedTask;
    }

    public override Task BeforeHandDraw(Player player, PlayerChoiceContext context, ICombatState combatState)
    {
        if (player == Owner)
            BeginTurn();
        return Task.CompletedTask;
    }

    public override async Task AfterCardDrawnEarly(PlayerChoiceContext context, CardModel card, bool fromHandDraw)
    {
        if (card.Owner != Owner || !DuringOwnerTurn)
            return;

        BeginTurn();
        if (_draws >= 6)
            return;
        _draws++;
        InvokeDisplayAmountChanged();
        if (_draws != 6)
            return;

        Flash();
        var caught = await CardPileCmd.Draw(context, Light ? 1 : 2, Owner, fromHandDraw);
        foreach (var bonusCard in caught)
            bonusCard.SetToFreeThisTurn();
    }

    private void BeginTurn()
    {
        if (_turn == Turn)
            return;
        _turn = Turn;
        _draws = 0;
        InvokeDisplayAmountChanged();
    }
}

public sealed class FullPlatter : YuzuRelic
{
    private int _lastTurn;

    public override Task BeforeCombatStart()
    {
        _lastTurn = -1;
        return Task.CompletedTask;
    }

    public override Task BeforeHandDraw(Player player, PlayerChoiceContext context, ICombatState combatState) =>
        player == Owner ? CheckHand(context) : Task.CompletedTask;

    public override Task AfterCardChangedPiles(CardModel card, PileType oldPileType, AbstractModel? clonedBy) =>
        card.Owner == Owner && oldPileType != PileType.Hand && card.Pile?.Type == PileType.Hand
            ? CheckHand(new ThrowingPlayerChoiceContext()) : Task.CompletedTask;

    private async Task CheckHand(PlayerChoiceContext context)
    {
        if (!DuringOwnerTurn || _lastTurn == Turn || PileType.Hand.GetPile(Owner).Cards.Count < 8)
            return;

        _lastTurn = Turn;
        Flash();
        await CreatureCmd.GainBlock(Owner.Creature, Light ? 12 : 20, ValueProp.Unpowered, null);
        var enemies = Owner.Creature.CombatState!.HittableEnemies.ToArray();
        if (enemies.Length > 0)
            await CreatureCmd.Damage(context, enemies, Light ? 10 : 20, ValueProp.Unpowered, Owner.Creature, null, null);
    }
}

public sealed class EmptyPlatter : YuzuRelic
{
    private bool _pending;
    private int _drawTurn;

    public override Task BeforeCombatStart()
    {
        _pending = false;
        _drawTurn = -1;
        return Task.CompletedTask;
    }

    public override Task BeforeSideTurnEnd(PlayerChoiceContext context, CombatSide side, IEnumerable<Creature> participants)
    {
        if (side != CombatSide.Player || !Owner.Creature.IsAlive || !participants.Contains(Owner.Creature))
            return Task.CompletedTask;

        _pending = PileType.Hand.GetPile(Owner).IsEmpty;
        if (!_pending)
            return Task.CompletedTask;
        Flash();
        return CreatureCmd.GainBlock(Owner.Creature, Light ? 10 : 20, ValueProp.Unpowered, null);
    }

    public override Task BeforeHandDraw(Player player, PlayerChoiceContext context, ICombatState combatState)
    {
        if (player != Owner || !_pending)
            return Task.CompletedTask;
        _pending = false;
        _drawTurn = Turn;
        Flash();
        return PlayerCmd.GainEnergy(Light ? 1 : 2, player);
    }

    public override decimal ModifyHandDraw(Player player, decimal count) =>
        player == Owner && _drawTurn == Turn ? count + (Light ? 1 : 2) : count;
}

public sealed class BananaShower : YuzuRelic
{
    public override async Task BeforeHandDraw(Player player, PlayerChoiceContext context, ICombatState combatState)
    {
        if (player != Owner || Turn != 3)
            return;
        Flash();
        await CreatureCmd.Heal(Owner.Creature, Light ? 5 : 10);
        await PlayerCmd.GainEnergy(Light ? 2 : 3, Owner);
    }

    public override decimal ModifyHandDraw(Player player, decimal count) =>
        player == Owner && Turn == 3 ? count + (Light ? 2 : 3) : count;
}

public sealed class Harvest : YuzuRelic
{
    public override bool TryModifyRewards(Player player, List<Reward> rewards, AbstractRoom? room)
    {
        if (player != Owner || player.RunState.CurrentActIndex != 2 || room is not CombatRoom { RoomType: RoomType.Elite })
            return false;
        rewards.Add(new RelicReward(RelicRarity.Rare, player));
        if (Light)
            rewards.Add(new RelicReward(RelicRarity.Rare, player));
        else
            rewards.Add(new GoldReward(100, player));
        return true;
    }
}

public sealed class FinishLine : YuzuRelic
{
    private bool InBossFight => Owner.RunState.CurrentRoom is CombatRoom { RoomType: RoomType.Boss };

    public override async Task BeforeCombatStart()
    {
        if (!InBossFight)
            return;
        Flash();
        var target = Owner.Creature;
        var context = new ThrowingPlayerChoiceContext();
        int amount = Light ? 2 : 4;
        await PowerCmd.Apply<StrengthPower>(context, target, amount, target, null);
        await PowerCmd.Apply<DexterityPower>(context, target, amount, target, null);
    }

    public override Task BeforeHandDraw(Player player, PlayerChoiceContext context, ICombatState combatState) =>
        player == Owner && Turn == 1 && InBossFight
            ? PlayerCmd.GainEnergy(Light ? 2 : 3, Owner) : Task.CompletedTask;
}
