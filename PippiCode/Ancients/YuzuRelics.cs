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

public sealed class CatcherPlatter : YuzuRelic
{
    private int _waitingTurn;

    public override Task BeforeCombatStart()
    {
        _waitingTurn = 0;
        return Task.CompletedTask;
    }

    public override async Task AfterPlayerTurnStart(PlayerChoiceContext context, Player player)
    {
        if (player != Owner || !DuringOwnerTurn)
            return;
        if (Reworked)
        {
            _waitingTurn = Turn <= 2 ? Turn : 0;
            await TakeOne(context);
            return;
        }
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

    private async Task TakeOne(PlayerChoiceContext context)
    {
        if (_waitingTurn == 0 || Turn != _waitingTurn || !DuringOwnerTurn)
            return;
        var hand = PileType.Hand.GetPile(Owner);
        if (hand.Cards.Count >= LightHandLimit.For(Owner))
            return;

        // Top means the *actual* draw order. Don't move or shuffle the other cards.
        var draw = PileType.Draw.GetPile(Owner);
        var options = draw.Cards.Take(3).ToArray();
        _waitingTurn = 0;
        if (options.Length == 0)
            return;
        Flash();
        var chosen = (await CardSelectCmd.FromSimpleGrid(context, options, Owner,
            new CardSelectorPrefs(SelectionScreenPrompt, 1, 1) { Cancelable = false })).FirstOrDefault();
        if (chosen?.Pile == draw && options.Contains(chosen) && DuringOwnerTurn && hand.Cards.Count < LightHandLimit.For(Owner))
            await CardPileCmd.Add(chosen, hand);
    }

    // The game checks the hand at the end of each card/potion. Reuse that synchronized choice context:
    // a hand-full opening must not prompt mid-draw, mid-effect or at the end-of-turn flush.
    [HarmonyPatch(typeof(CombatManager), nameof(CombatManager.CheckForEmptyHand),
        typeof(CombatId?), typeof(PlayerChoiceContext), typeof(Player))]
    private static class DeferredPick
    {
        private static void Postfix(CombatId? combatId, PlayerChoiceContext choiceContext, Player player, ref Task __result)
        {
            if (player.GetRelic<CatcherPlatter>() is { IsMelted: false, _waitingTurn: > 0 } catcher)
                __result = Resume(__result, combatId, choiceContext, player, catcher);
        }

        private static async Task Resume(Task prior, CombatId? id, PlayerChoiceContext context, Player player, CatcherPlatter catcher)
        {
            await prior;
            var manager = CombatManager.Instance;
            if (!manager.IsCurrentLiveCombat(id) || manager.IsExecutingCardOrPotionEffect(player)
                || player.PlayerCombatState?.Phase != PlayerTurnPhase.Play)
                return;
            context.PushModel(catcher);
            try { await catcher.TakeOne(context); }
            finally { context.PopModel(catcher); }
        }
    }
}

public sealed class FreshBox : YuzuRelic
{
    public override bool HasUponPickupEffect => !Reworked;

    public override async Task AfterObtained()
    {
        if (Reworked)
            return;
        var chosen = await CardSelectCmd.FromDeckGeneric(Owner, ChooseAtMost(Light ? 2 : 3),
            card => !TwinDeckMarks.HasFreshBox(card));
        foreach (var card in chosen)
        {
            TwinDeckMarks.MarkFreshBox(card);
            CardCmd.Preview(card);
        }
    }

    public override async Task BeforeFlush(PlayerChoiceContext context, Player player)
    {
        if (player != Owner || !Reworked || !player.Creature.IsAlive ||
            !PileType.Hand.GetPile(player).Cards.Any(card => !card.ShouldRetainThisTurn))
            return;

        var chosen = await CardSelectCmd.FromHand(context, player, ChooseAtMost(2),
            card => !card.ShouldRetainThisTurn, this);
        foreach (var card in chosen)
        {
            if (card.Pile?.Type != PileType.Hand || card.Owner != player)
                continue;
            card.GiveSingleTurnRetain();
        }
        if (chosen.Any())
            Flash();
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
    private int _offeredTurn;
    public override bool HasUponPickupEffect => !Reworked;

    public override async Task AfterObtained()
    {
        if (Reworked)
            return;
        var selected = (await CardSelectCmd.FromDeckForRemoval(Owner, ChooseAtMost(Light ? 3 : 4))).ToArray();
        if (selected.Length > 0)
            await CardPileCmd.RemoveFromDeck(selected);
        await CreatureCmd.GainMaxHp(Owner.Creature, Light ? 6 : 12);
    }

    public override Task BeforeCombatStart()
    {
        _offeredTurn = 0;
        if (Reworked) Status = RelicStatus.Normal;
        return Task.CompletedTask;
    }

    public override async Task AfterPlayerTurnStart(PlayerChoiceContext context, Player player)
    {
        // Use the owner-scoped, synchronized post-draw hook (as Toasty Mittens does).
        if (player != Owner || !Reworked || IsMelted || !DuringOwnerTurn) return;
        int turn = Turn;
        if (_offeredTurn == turn) return;
        _offeredTurn = turn;
        var hand = PileType.Hand.GetPile(player);
        var manager = CombatManager.Instance;
        var id = manager.CurrentCombatId;
        Flash();
        if (!hand.IsEmpty)
        {
            var prompt = new LocString("relics", Id.Entry + ".startPrompt");
            var prefs = new CardSelectorPrefs(prompt, 0, 1) { Cancelable = true, RequireManualConfirmation = true };
            var chosen = (await CardSelectCmd.FromHand(context, player, prefs, null, this)).FirstOrDefault();
            if (turn != Turn || !manager.IsCurrentLiveCombat(id)) return;
            if (chosen?.Pile == hand && chosen.Owner == player)
            {
                SongDeletion.Track(chosen, PileType.Hand, true);
                await CardPileCmd.RemoveFromCombat(chosen);
            }
        }

        // The optional deletion and the draw are independent.
        if (turn != Turn || !manager.IsCurrentLiveCombat(id)) return;
        await CardPileCmd.Draw(context, player);
        if (player.PlayerCombatState?.Phase == PlayerTurnPhase.Play)
            await manager.CheckForEmptyHand(id, context, player);
    }
}

public sealed class Hyperdash : YuzuRelic
{
    private int _turn;
    private int _draws;

    protected override IEnumerable<IHoverTip> ExtraHoverTips => (IsMutable ? Reworked : Light)
        ? [new HoverTip(new LocString("card_keywords", "PIPPI-RECOVER.title"),
            new LocString("card_keywords", "PIPPI-RECOVER.description"))]
        : [];

    public override bool ShowCounter => IsMutable && !Reworked && CombatManager.Instance.IsInProgress;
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
        if (player == Owner && !Reworked)
            BeginTurn();
        return Task.CompletedTask;
    }

    public override Task AfterCardChangedPiles(CardModel card, PileType oldPileType, AbstractModel? clonedBy)
    {
        if (Reworked && oldPileType == PileType.Exhaust && card.Owner == Owner && card.Pile?.Type == PileType.Hand)
        {
            // Only waive energy. Combo, BPM and any other resource costs still apply.
            card.EnergyCost.SetThisTurn(0);
            Flash();
        }
        return Task.CompletedTask;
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
            Owner.PlayerCombatState is { Hand.Cards.Count: >= 8 })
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
    private int _emptiedTurn;
    private bool _pending;
    private int _drawTurn;

    public override Task BeforeCombatStart()
    {
        _emptiedTurn = 0;
        _pending = false;
        _drawTurn = -1;
        return Task.CompletedTask;
    }

    public override Task AfterCardChangedPiles(CardModel card, PileType oldPileType, AbstractModel? clonedBy)
    {
        // Arm only on an actual nonempty -> empty transition in the play phase. The turn marker
        // prevents a previous flush or Ethereal cleanup from funding a later turn with no cards.
        if (oldPileType == PileType.Hand && card.Owner == Owner && Reworked &&
            Owner.PlayerCombatState is { Phase: PlayerTurnPhase.Play, Hand.IsEmpty: true })
            _emptiedTurn = Turn;
        return Task.CompletedTask;
    }

    public override async Task AfterHandEmptied(PlayerChoiceContext context, Player player)
    {
        // This hook runs after the whole outer action, not while the played card is leaving the hand.
        if (player != Owner || !Reworked || _emptiedTurn != Turn || !DuringOwnerTurn ||
            player.PlayerCombatState is not { Phase: PlayerTurnPhase.Play, Hand.IsEmpty: true })
            return;
        _emptiedTurn = 0;
        Flash();
        await CardPileCmd.Draw(context, 3, player);
        if (DuringOwnerTurn)
            await PlayerCmd.GainEnergy(1, player);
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
        if (Reworked || player != Owner || !_pending)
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

public sealed class Harvest : YuzuRelic
{
    private int _sacrifices;
    public override bool ShowCounter => IsMutable && Reworked;
    public override int DisplayAmount => _sacrifices;

    [SavedProperty]
    public int PippiHarvestSacrifices
    {
        get => _sacrifices;
        set
        {
            AssertMutable();
            _sacrifices = value;
            InvokeDisplayAmountChanged();
        }
    }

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

    private async Task Sacrifice()
    {
        Flash();
        if (PippiHarvestSacrifices == 0)
        {
            PippiHarvestSacrifices = 1;
            return;
        }

        var rarity = Owner.PlayerRng.Rewards.NextInt(2) == 0 ? RelicRarity.Uncommon : RelicRarity.Rare;
        static bool Eligible(RelicModel relic) => relic.Rarity is RelicRarity.Uncommon or RelicRarity.Rare;
        // Use the owner's seeded bag, not the shared shop RNG. The game's bag falls up, but never down.
        var reward = RelicFactory.PullNextRelicFromFront(Owner, rarity, Eligible);
        if (!Eligible(reward) && rarity == RelicRarity.Rare)
            reward = RelicFactory.PullNextRelicFromFront(Owner, RelicRarity.Uncommon, Eligible);
        if (!Eligible(reward))
            return; // Both pools depleted; keep the existing credit rather than award a common relic.
        PippiHarvestSacrifices = 0;
        await RelicCmd.Obtain(reward.ToMutable(), Owner);
    }

    private sealed class Offer
    {
        internal int InitialCount;
        internal bool Claimed;
    }

    // Wait until the native alternatives are built: Pael's Wing and Harvest must share ONE button
    // regardless of relic order. Keep the exact option index through a reroll (the game caches it).
    [HarmonyPatch(typeof(CardRewardAlternative), nameof(CardRewardAlternative.Generate))]
    private static class HarvestOption
    {
        private static readonly ConditionalWeakTable<CardReward, Offer> Offers = new();

        private static void Postfix(CardReward cardReward, ref IReadOnlyList<CardRewardAlternative> __result)
        {
            if (cardReward.Player.GetRelic<Harvest>() is not { IsMelted: false, Reworked: true } harvest)
                return;
            var offer = Offers.GetOrCreateValue(cardReward);
            offer.InitialCount = cardReward.Cards.Count();
            if (offer.Claimed || offer.InitialCount == 0)
                return;
            var buttons = __result.ToList();
            int index = buttons.FindIndex(b => b.OptionId.Equals("SACRIFICE", StringComparison.OrdinalIgnoreCase));
            var other = index >= 0 ? buttons[index] : null;
            var button = new CardRewardAlternative("SACRIFICE", async () =>
            {
                if (offer.Claimed)
                    return;
                offer.Claimed = true;
                bool whole = cardReward.Cards.Count() == offer.InitialCount;
                if (other != null)
                    await other.OnSelect();
                if (whole && !harvest.IsMelted)
                    await harvest.Sacrifice();
            }, PostAlternateCardRewardAction.EndSelectionAndCompleteReward);
            if (index >= 0)
                buttons[index] = button;
            else
            {
                int reroll = buttons.FindIndex(b => b.OptionId.Equals("REROLL", StringComparison.OrdinalIgnoreCase));
                if (buttons.Any(b => b.Hotkeys.Contains(button.Hotkeys[0])))
                    button.Hotkeys[0] = MegaInput.viewDeckAndTabLeft;
                buttons.Insert(reroll >= 0 ? reroll : buttons.Count, button);
            }
            __result = buttons;
        }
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

// Single-target draw sources share one bonus path. The bonus keeps native draw
// history and never starts another Banana bonus, including through another relic.
[HarmonyPatch(typeof(CardPileCmd), nameof(CardPileCmd.Draw),
    typeof(PlayerChoiceContext), typeof(decimal), typeof(Player), typeof(bool))]
internal static class YuzuDraw
{
    private static readonly AsyncLocal<Player?> BananaBonusOwner = new();

    private static BananaShower? Banana(Player player) =>
        BananaBonusOwner.Value != player && LightHandLimit.Enabled(player) &&
        player.GetRelic<BananaShower>() is { IsMelted: false } banana ? banana : null;

    [HarmonyPriority(Priority.First)]
    private static void Prefix(Player player, decimal count, out (FinishLine?, BananaShower?, CombatId?) __state)
    {
        __state = default;
        if (!LightHandLimit.Enabled(player) || CombatManager.Instance.IsOverOrEnding) return;
        var finish = player.GetRelic<FinishLine>() is { IsMelted: false } active ? active : null;
        var banana = count == 1 ? Banana(player) : null;
        __state = (finish, banana, CombatManager.Instance.CurrentCombatId);
        finish?.BeginDraw();
    }

    private static void Postfix(PlayerChoiceContext choiceContext, bool fromHandDraw,
        (FinishLine?, BananaShower?, CombatId?) __state, ref Task<IEnumerable<CardModel>> __result)
    {
        if (__state.Item2 is { } banana)
            __result = ExpandSingleDraw(__result, choiceContext, banana, __state.Item3, fromHandDraw);
        if (__state.Item1 is { } finish)
            __result = finish.EndDraw(__result, __state.Item3, choiceContext);
    }

    private static async Task<IEnumerable<CardModel>> ExpandSingleDraw(Task<IEnumerable<CardModel>> initial,
        PlayerChoiceContext context, BananaShower banana, CombatId? id, bool fromHandDraw)
    {
        var drawn = (await initial).ToArray();
        if (drawn.Length != 1) return drawn;
        return [.. drawn, .. await BananaBonus(context, banana, id, fromHandDraw)];
    }

    internal static async Task TargetedCardDrawn(PlayerChoiceContext context, ICombatState combat, CardModel card)
    {
        var id = CombatManager.Instance.CurrentCombatId;
        // Only call after the exact card has reached hand via a real targeted draw.
        CombatManager.Instance.History.CardDrawn(combat, card, false);
        await Hook.AfterCardDrawn(combat, context, card, false);
        card.InvokeDrawn();
        if (Banana(card.Owner) is { } banana)
            await BananaBonus(context, banana, id, fromHandDraw: false);
    }

    private static async Task<IEnumerable<CardModel>> BananaBonus(PlayerChoiceContext context, BananaShower relic,
        CombatId? id, bool fromHandDraw)
    {
        var player = relic.Owner;
        if (Banana(player) != relic || !CombatManager.Instance.IsCurrentLiveCombat(id) ||
            PileType.Hand.GetPile(player).Cards.Count >= LightHandLimit.For(player)) return [];

        var previous = BananaBonusOwner.Value;
        BananaBonusOwner.Value = player;
        try
        {
            var extra = (await CardPileCmd.Draw(context, 1, player, fromHandDraw)).ToArray();
            if (extra.Length > 0) relic.Flash();
            return extra;
        }
        finally { BananaBonusOwner.Value = previous; }
    }
}
