using System.Runtime.CompilerServices;
using HarmonyLib;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.ControllerInput;
using MegaCrit.Sts2.Core.Entities.CardRewardAlternatives;
using MegaCrit.Sts2.Core.Entities.Rewards;
using MegaCrit.Sts2.Core.Factories;
using MegaCrit.Sts2.Core.Saves.Runs;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Rewards;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.ValueProps;
using Pippi.PippiCode.Character;
using Pippi.PippiCode.Relics;
using VoidCard = MegaCrit.Sts2.Core.Models.Cards.Void;

namespace Pippi.PippiCode.Ancients;

public abstract class YuzuRelic : PippiRelic
{
    public override RelicRarity Rarity => RelicRarity.Ancient;
    protected bool Light => IsMutable ? LightMode.For(Owner) : LightMode.Current;
    protected bool Reworked => IsMutable && LightHandLimit.Enabled(Owner);
    protected int Turn => Owner.PlayerCombatState?.TurnNumber ?? 0;

    protected bool DuringOwnerTurn => Turn > 0 && Owner.Creature.IsAlive &&
        Owner.Creature.CombatState?.CurrentSide == CombatSide.Player && !CombatManager.Instance.IsOverOrEnding;

    protected CardSelectorPrefs ChooseAtMost(int count) =>
        new(SelectionScreenPrompt, 0, count) { Cancelable = true, RequireManualConfirmation = true };
}

public sealed partial class CatcherPlatter : YuzuRelic
{

    public override Task BeforeCombatStart()
    {
        _assigned = false;
        return Task.CompletedTask;
    }

    public override async Task AfterPlayerTurnStart(PlayerChoiceContext context, Player player)
    {
        if (player != Owner || !DuringOwnerTurn)
            return;
        if (Reworked) return;
        if (Turn != 1)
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

public sealed partial class FreshBox : YuzuRelic
{
    public override bool HasUponPickupEffect => true;

    public override async Task AfterObtained()
    {
        if (Reworked)
        {
            await PickType();
            return;
        }
        var chosen = await CardSelectCmd.FromDeckGeneric(Owner, ChooseAtMost(Light ? 2 : 3),
            card => !TwinDeckMarks.HasFreshBox(card));
        foreach (var card in chosen)
        {
            TwinDeckMarks.MarkFreshBox(card);
            CardCmd.Preview(card);
        }
    }

    public override Task BeforeFlush(PlayerChoiceContext context, Player player)
    {
        if (player == Owner && Reworked && player.Creature.IsAlive)
        {
            foreach (var card in PileType.Hand.GetPile(player).Cards)
                if (card.Type == KeptType && !card.ShouldRetainThisTurn) card.GiveSingleTurnRetain();
        }
        return Task.CompletedTask;
    }

    public override Task AfterFlush(PlayerChoiceContext context, Player player,
        IReadOnlyCollection<CardModel> discardedCards, IReadOnlyCollection<CardModel> retainedCards)
    {
        if (player != Owner || Reworked)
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
        if (Reworked)
        {
            var pick = (await CardSelectCmd.FromDeckForRemoval(Owner, new CardSelectorPrefs(SelectionScreenPrompt, 1)))
                .FirstOrDefault();
            if (pick != null)
                await CardPileCmd.RemoveFromDeck(Owner.Deck.Cards.Where(c => c.Id == pick.Id && c.IsRemovable).ToArray());
            return;
        }
        var selected = (await CardSelectCmd.FromDeckForRemoval(Owner, ChooseAtMost(Light ? 3 : 4))).ToArray();
        if (selected.Length > 0) await CardPileCmd.RemoveFromDeck(selected);
        await CreatureCmd.GainMaxHp(Owner.Creature, Light ? 6 : 12);
    }
}

public sealed class Hyperdash : YuzuRelic
{
    private int _turn;
    private int _draws;
    private bool _recovered;

    protected override IEnumerable<IHoverTip> ExtraHoverTips => (IsMutable ? Reworked : Light)
        ? [new HoverTip(new LocString("card_keywords", "PIPPI-RECOVER.title"),
            new LocString("card_keywords", "PIPPI-RECOVER.description"))]
        : [];

    public override bool ShowCounter => IsMutable && !Reworked && CombatManager.Instance.IsInProgress;
    public override int DisplayAmount => _draws;

    public override Task BeforeCombatStart()
    {
        _turn = -1;
        _recovered = false;
        _draws = 0;
        InvokeDisplayAmountChanged();
        return Task.CompletedTask;
    }

    public override Task BeforeHandDraw(Player player, PlayerChoiceContext context, ICombatState combatState)
    {
        if (player == Owner) BeginTurn();
        return Task.CompletedTask;
    }

    public override async Task AfterCardChangedPiles(CardModel card, PileType oldPileType, AbstractModel? clonedBy)
    {
        if (!Reworked || card.Owner != Owner || oldPileType != PileType.Play ||
            card.Pile?.Type != PileType.Exhaust || !card.Keywords.Contains(CardKeyword.Exhaust) ||
            !DuringOwnerTurn || IsMelted) return;
        BeginTurn();
        if (_recovered || PileType.Hand.GetPile(Owner).Cards.Count >= LightHandLimit.For(Owner)) return;
        _recovered = true;
        Flash();
        await CardPileCmd.Add(card, PileType.Hand);
        if (card.Pile?.Type == PileType.Hand)
        {
            // The original play still has to clear its "until played" modifiers.
            card.EnergyCost.SetThisTurn(0);
            card.SetStarCostThisTurn(0);
        }
    }

    public override async Task AfterCardDrawnEarly(PlayerChoiceContext context, CardModel card, bool fromHandDraw)
    {
        if (Reworked || card.Owner != Owner || !DuringOwnerTurn)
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
        _recovered = false;
        _draws = 0;
        InvokeDisplayAmountChanged();
    }
}

public sealed class FullPlatter : YuzuRelic
{
    private int _lastTurn;

    public override bool TryModifyEnergyCostInCombat(CardModel card, decimal originalCost, out decimal modifiedCost)
    {
        modifiedCost = originalCost;
        if (Reworked && card.Owner == Owner && originalCost > 0 && !card.EnergyCost.CostsX &&
            Owner.PlayerCombatState is { Hand.Cards.Count: >= 9 })
            modifiedCost = Math.Max(0, originalCost - 1);
        return modifiedCost != originalCost;
    }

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
        if (Reworked || !DuringOwnerTurn || _lastTurn == Turn || PileType.Hand.GetPile(Owner).Cards.Count < 8)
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
        if (Reworked || side != CombatSide.Player || !Owner.Creature.IsAlive || !participants.Contains(Owner.Creature))
            return Task.CompletedTask;

        _pending = PileType.Hand.GetPile(Owner).IsEmpty;
        if (!_pending)
            return Task.CompletedTask;
        Flash();
        return CreatureCmd.GainBlock(Owner.Creature, Light ? 10 : 20, ValueProp.Unpowered, null);
    }

    public override Task BeforeHandDraw(Player player, PlayerChoiceContext context, ICombatState combatState)
    {
        if (Reworked && player == Owner)
        {
            Flash();
            return PlayerCmd.GainEnergy(1, player);
        }
        if (player != Owner || !_pending)
            return Task.CompletedTask;
        _pending = false;
        _drawTurn = Turn;
        Flash();
        return PlayerCmd.GainEnergy(Light ? 1 : 2, player);
    }

    public override decimal ModifyHandDraw(Player player, decimal count) =>
        !Reworked && player == Owner && _drawTurn == Turn ? count + (Light ? 1 : 2) : count;
}

public sealed class BananaShower : YuzuRelic
{
    protected override IEnumerable<IHoverTip> ExtraHoverTips => (IsMutable ? Reworked : Light)
        ? [new CardHoverTip(ModelDb.Card<VoidCard>()), new CardHoverTip(ModelDb.Card<Cards.Banana>())]
        : [];

    public override async Task AfterShuffle(PlayerChoiceContext context, Player shuffler)
    {
        if (!Reworked || shuffler != Owner || Owner.Creature.CombatState is not { } battle ||
            IsMelted || CombatManager.Instance.IsOverOrEnding) return;
        Flash();
        var cards = new CardModel[6];
        for (int i = 0; i < 3; i++)
        {
            cards[i] = battle.CreateCard(ModelDb.Card<VoidCard>(), Owner);
            cards[i + 3] = battle.CreateCard(ModelDb.Card<Cards.Banana>(), Owner);
        }
        await CardPileCmd.AddGeneratedCardsToCombat(cards, PileType.Draw, Owner, CardPilePosition.Random);
    }

    public override async Task AfterCardDrawnEarly(PlayerChoiceContext context, CardModel card, bool fromHandDraw)
    {
        if (!Reworked || card.Owner != Owner || card is not Cards.Banana || card.Pile?.Type != PileType.Hand) return;
        SongDeletion.Track(card, PileType.Hand);
        await CardPileCmd.RemoveFromCombat(card);
        await CardPileCmd.Draw(context, 2, Owner);
        await PlayerCmd.GainEnergy(2, Owner);
    }

    public override async Task BeforeHandDraw(Player player, PlayerChoiceContext context, ICombatState combatState)
    {
        if (Reworked || player != Owner || Turn != 3)
            return;
        Flash();
        await CreatureCmd.Heal(Owner.Creature, Light ? 5 : 10);
        await PlayerCmd.GainEnergy(Light ? 2 : 3, Owner);
    }

    public override decimal ModifyHandDraw(Player player, decimal count) =>
        !Reworked && player == Owner && Turn == 3 ? count + (Light ? 2 : 3) : count;
}

public sealed partial class Harvest : YuzuRelic
{
    [SavedProperty] public int PippiHarvestSacrifices { get; set; }

    public override bool TryModifyRewards(Player player, List<Reward> rewards, AbstractRoom? room)
    {
        if (Reworked || player != Owner || player.RunState.CurrentActIndex != 2 ||
            room is not CombatRoom { RoomType: RoomType.Elite })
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
    private int _drawDepth;
    private int _shuffles;
    private int _bonuses;

    public override async Task BeforeCombatStart()
    {
        _bonuses = _drawDepth = _shuffles = 0;
        if (Reworked || !InBossFight)
            return;
        Flash();
        var target = Owner.Creature;
        var context = new ThrowingPlayerChoiceContext();
        int amount = Light ? 2 : 4;
        await PowerCmd.Apply<StrengthPower>(context, target, amount, target, null);
        await PowerCmd.Apply<DexterityPower>(context, target, amount, target, null);
    }

    public override Task BeforeHandDraw(Player player, PlayerChoiceContext context, ICombatState combatState) =>
        !Reworked && player == Owner && Turn == 1 && InBossFight
            ? PlayerCmd.GainEnergy(Light ? 2 : 3, Owner) : Task.CompletedTask;

    public override void ModifyShuffleOrder(Player player, List<CardModel> cards, bool isInitialShuffle)
    {
        if (player == Owner && Reworked && !isInitialShuffle && cards.Any(c => c.Pile?.Type == PileType.Discard))
            _shuffles++;
    }

    public override Task AfterShuffle(PlayerChoiceContext context, Player shuffler)
    {
        if (shuffler != Owner || !Reworked || _shuffles <= 0)
            return Task.CompletedTask;
        _shuffles--;
        _bonuses++;
        return _drawDepth == 0 ? PayBonuses(context) : Task.CompletedTask;
    }

    private async Task PayBonuses(PlayerChoiceContext context)
    {
        while (_bonuses > 0 && !CombatManager.Instance.IsOverOrEnding)
        {
            _bonuses--;
            Flash();
            await PlayerCmd.GainEnergy(1, Owner);
            // Never force another shuffle just to fulfill the bonus draw.
            if (!PileType.Draw.GetPile(Owner).IsEmpty)
                await CardPileCmd.Draw(context, Owner);
        }
    }

    internal void BeginDraw() => _drawDepth++;

    internal async Task<IEnumerable<CardModel>> EndDraw(Task<IEnumerable<CardModel>> draw,
        CombatId? combatId, PlayerChoiceContext context)
    {
        IEnumerable<CardModel> result;
        try { result = await draw; }
        finally
        {
            if (combatId == CombatManager.Instance.CurrentCombatId)
                _drawDepth--;
        }
        if (CombatManager.Instance.IsCurrentLiveCombat(combatId) && _drawDepth == 0 && _bonuses > 0)
            await PayBonuses(context);
        return result;
    }
}

// Defer Finish Line until the entire draw (including bonus draws) has settled.
[HarmonyPatch(typeof(CardPileCmd), nameof(CardPileCmd.Draw),
    typeof(PlayerChoiceContext), typeof(decimal), typeof(Player), typeof(bool))]
internal static class YuzuDraw
{
    [HarmonyPriority(Priority.First)]
    private static void Prefix(Player player, out (FinishLine?, CombatId?) __state)
    {
        __state = default;
        if (!LightHandLimit.Enabled(player) || CombatManager.Instance.IsOverOrEnding) return;
        var finish = player.GetRelic<FinishLine>() is { IsMelted: false } active ? active : null;
        __state = (finish, CombatManager.Instance.CurrentCombatId);
        finish?.BeginDraw();
    }

    private static void Postfix(PlayerChoiceContext choiceContext, (FinishLine?, CombatId?) __state,
        ref Task<IEnumerable<CardModel>> __result)
    {
        if (__state.Item1 is { } finish)
            __result = finish.EndDraw(__result, __state.Item2, choiceContext);
    }

    internal static async Task TargetedCardDrawn(PlayerChoiceContext context, ICombatState combat, CardModel card)
    {
        CombatManager.Instance.History.CardDrawn(combat, card, false);
        await Hook.AfterCardDrawn(combat, context, card, false);
        card.InvokeDrawn();
    }
}
