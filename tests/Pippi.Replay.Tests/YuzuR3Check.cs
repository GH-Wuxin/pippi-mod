using HarmonyLib;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Nodes.Relics;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.CardRewardAlternatives;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.Entities.Rewards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Map;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Cards;
using MegaCrit.Sts2.Core.Models.Encounters;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Rewards;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.ValueProps;
using Pippi.PippiCode.Ancients;

public static partial class ReplayCheck
{
    // light-r3-yuzu exercises all nine existing IDs. normal-r3-yuzu-other covers their Standard counterparts.
    private static async Task VerifyYuzuLight(Player player, RunManager manager, Choices choices)
    {
        void Yes(string label, bool ok) => Check("Yuzu: " + label, ok ? 1 : 0, 1);
        var run = player.RunState;
        var creature = player.Creature;
        var cm = CombatManager.Instance;
        foreach (var gift in player.Relics.OfType<YuzuRelic>().ToArray())
            await RelicCmd.Remove(gift);
        int hp = creature.MaxHp;
        var deck = player.Deck.Cards.ToArray();
        var pitting = await RelicCmd.Obtain<Pitting>(player);
        var box = await RelicCmd.Obtain<FreshBox>(player);
        Yes("no Light pickup effect", !pitting.HasUponPickupEffect && !box.HasUponPickupEffect);
        Yes("neither HP nor the permanent deck changes", creature.MaxHp == hp && deck.SequenceEqual(player.Deck.Cards));
        Yes("Pitting unavailable outside combat", !pitting.CanActivate);

        var harvest = await RelicCmd.Obtain<Harvest>(player);
        var elite = new CombatRoom(ModelDb.Encounter<KnightsElite>().ToMutable(), run);
        var bonus = new RewardsSet(player).EmptyForRoom(elite);
        await bonus.GenerateWithoutOffering();
        Check("Harvest no longer grants automatic elite loot", bonus.Rewards.OfType<RelicReward>().Count(), 0);
        CardReward Offer()
        {
            var options = CardCreationOptions.ForNonCombatWithUniformOdds([player.Character.CardPool],
                static c => c.Rarity == CardRarity.Common);
            var reward = new CardReward(options, 3, player);
            reward.Populate();
            return reward;
        }
        var first = CardRewardAlternative.Generate(Offer());
        var skipped = first.Single(x => x.OptionId.Equals("SKIP", StringComparison.OrdinalIgnoreCase));
        await skipped.OnSelect();
        Check("Plain skip is not a sacrifice", harvest.DisplayAmount, 0);
        var sacrifice = first.Single(x => x.OptionId == "SACRIFICE");
        Yes("sacrifice consumes a whole reward", sacrifice.AfterSelected == PostAlternateCardRewardAction.EndSelectionAndCompleteReward);
        await sacrifice.OnSelect();
        await sacrifice.OnSelect();
        Check("A reward credits only once", harvest.DisplayAmount, 1);
        Check("Native save/restore preserves Harvest", RelicModel.FromSerializable(harvest.ToSerializable()).DisplayAmount, 1);
        var relics = player.Relics.ToArray();
        await CardRewardAlternative.Generate(Offer()).Single(x => x.OptionId == "SACRIFICE").OnSelect();
        var loot = player.Relics.Except(relics).Single();
        Yes("second sacrifice grants one uncommon or rare", loot.Rarity is RelicRarity.Uncommon or RelicRarity.Rare);
        Check("Harvest keeps only the remainder", harvest.DisplayAmount, 0);
        await RelicCmd.Remove(loot);
        var wing = await RelicCmd.Obtain<MegaCrit.Sts2.Core.Models.Relics.PaelsWing>(player);
        var shared = CardRewardAlternative.Generate(Offer());
        Check("Pael's Wing and Harvest share one button", shared.Count(c => c.OptionId == "SACRIFICE"), 1);
        await shared.Single(c => c.OptionId == "SACRIFICE").OnSelect();
        Yes("Both relics count the sacrifice", harvest.DisplayAmount == 1 && wing.DisplayAmount == 1);
        await RelicCmd.Remove(wing);
        var rerollable = Offer();
        rerollable.CanReroll = true;
        var rerollButtons = CardRewardAlternative.Generate(rerollable);
        Yes("Harvest preserves Skip and Reroll", rerollButtons.Select(o => o.OptionId.ToUpperInvariant())
            .SequenceEqual(["SKIP", "SACRIFICE", "REROLL"]));
        await RelicCmd.Remove(harvest);

        // Leave enough draws for the first four turns so Finish Line cannot contaminate the empty-hand tests.
        while (player.Deck.Cards.Count < 48)
            await CardPileCmd.Add(run.CreateCard(ModelDb.Card<DefendIronclad>(), player), PileType.Deck);
        var tray = await RelicCmd.Obtain<CatcherPlatter>(player);
        var hyper = await RelicCmd.Obtain<Hyperdash>(player);
        var finish = await RelicCmd.Obtain<FinishLine>(player);
        await manager.EnterRoomDebug(RoomType.Boss, MapPointType.Boss, ModelDb.Encounter<TestSubjectBoss>().ToMutable(), false);
        await WaitFor(() => player.PlayerCombatState is { TurnNumber: 1, Phase: PlayerTurnPhase.Play }, "Yuzu Light first turn");
        var state = player.PlayerCombatState!;
        var hand = state.Hand;
        var draw = state.DrawPile;
        var discard = state.DiscardPile;
        var context = new BlockingPlayerChoiceContext();
        Task EmptyCheck() => cm.CheckForEmptyHand(cm.CurrentCombatId, context, player);
        async Task Advance(int turn)
        {
            await CreatureCmd.GainBlock(creature, 200, ValueProp.Unpowered, null);
            PlayerCmd.EndTurn(player, canBackOut: false);
            await WaitFor(() => state.TurnNumber == turn && state.Phase == PlayerTurnPhase.Play, $"Yuzu Light turn {turn}");
        }
        async Task<CardModel> Add<T>(PileType pile = PileType.Hand) where T : CardModel
        {
            var card = creature.CombatState!.CreateCard<T>(player);
            var result = await CardPileCmd.AddGeneratedCardToCombat(card, pile, player);
            if (!result.success || card.Pile?.Type != pile)
                throw new InvalidOperationException("failed to set up " + card.Id + " at " + pile);
            return card;
        }
        int LocalCost(CardModel card) => card.EnergyCost.GetWithModifiers(CostModifiers.Local);

        Check("No boss strength", creature.GetPowerAmount<StrengthPower>(), 0);
        Check("No boss dexterity", creature.GetPowerAmount<DexterityPower>(), 0);
        Check("No bonus energy from the opening shuffle", state.Energy, state.MaxEnergy);
        Check("Opening pick is added after normal draw", hand.Cards.Count, 6);
        Check("Catcher offers only the top 3", choices.LastPool, 3);
        Check("Catcher only picks 1", choices.LastLimit, 1);
        Yes("Catcher grants no free energy cost", hand.Cards.All(c => LocalCost(c) == c.EnergyCost.GetWithModifiers(CostModifiers.None)));
        Yes("Hyperdash no longer counts draws", !hyper.ShowCounter);
        Yes("Pitting available on turn 1", pitting.CanActivate);
        choices.Count = 0;
        await pitting.Activate(context);
        Yes("Cancel leaves the charge intact", pitting.CanActivate && hand.Cards.Count == 6);
        var deleted = hand.Cards.First(c => c.DeckVersion != null);
        var original = deleted.DeckVersion!;
        var replacement = draw.Cards[0];
        choices.Preferred = deleted;
        // Trigger the same handler called by the inventory button. The shared net action and
        // CardSelectorStack, not an ad-hoc test path, must apply the chosen deletion.
        AccessTools.Method(typeof(NRelicInventory), "OnRelicClicked").Invoke(NRun.Instance!.GlobalUi.RelicInventory, [pitting]);
        await WaitFor(() => !pitting.CanActivate && deleted.Pile == null && replacement.Pile == hand, "Pitting inventory click");
        Yes("Pitting deletes in combat only, without Exhaust", deleted.Pile == null && player.Deck.Cards.Contains(original)
            && !state.ExhaustPile.Cards.Contains(deleted));
        Yes("Pitting then draws one", hand.Cards.Count == 6 && replacement.Pile == hand);
        await pitting.Activate(context);
        Yes("Cannot activate twice", !pitting.CanActivate && hand.Cards.Count == 6);

        var full = await RelicCmd.Obtain<FullPlatter>(player);
        var bash = await Add<Bash>();
        Check("Seven cards: normal price", bash.EnergyCost.GetAmountToSpend(), 2);
        var defense = await Add<DefendIronclad>();
        Check("Eight cards: -1", bash.EnergyCost.GetAmountToSpend(), 1);
        Check("Discount floors at zero", defense.EnergyCost.GetAmountToSpend(), 0);
        int startingEnergy = state.Energy;
        Yes("Discounted eighth card plays manually", defense.TryManualPlay(null));
        await WaitFor(() => defense.Pile?.Type == PileType.Discard && !cm.IsExecutingCardOrPotionEffect(player), "discounted defense");
        Check("Full Platter charges using the pre-play hand", state.Energy, startingEnergy);
        Check("Seven again: normal price", bash.EnergyCost.GetAmountToSpend(), 2);
        await RelicCmd.Remove(full);

        var recycle = await Add<Bash>(PileType.Exhaust);
        await CardPileCmd.Add(recycle, hand);
        Check("Hyperdash makes recovery free", LocalCost(recycle), 0);
        Check("A generated card stays full price", LocalCost(bash), 2);
        await CardPileCmd.Add(hand.Cards.Where(c => c != recycle && c != bash).ToArray(), discard);
        var banana = await RelicCmd.Obtain<BananaShower>(player);
        var top = draw.Cards.Take(2).ToArray();
        var single = await CardPileCmd.Draw(context, player);
        Yes("Banana replaces a singleton, no recursion", single == top[0] && hand.Cards.Count == 4 && top.All(c => c.Pile == hand));
        Check("Multi-draw unchanged", (await CardPileCmd.Draw(context, 2, player)).Count(), 2);
        await RelicCmd.Remove(banana);
        await CardPileCmd.Add(hand.Cards.Where(c => c != recycle && c != bash).ToArray(), discard);
        var ethereal = await Add<DefendIronclad>();
        ethereal.AddKeyword(CardKeyword.Ethereal);
        var empty = await RelicCmd.Obtain<EmptyPlatter>(player);
        choices.Count = 2;
        await Advance(2);
        Yes("Fresh Box retains both chosen cards", recycle.Pile == hand && bash.Pile == hand);
        Yes("Ethereal resolves normally", ethereal.Pile == state.ExhaustPile);
        Check("No old retain discount", LocalCost(bash), 2);
        Check("Hyperdash expires at end of turn", LocalCost(recycle), 2);
        Check("Empty Platter limits hand to 5", hand.Cards.Count, 5);
        Check("Native draw obeys the cap", (await CardPileCmd.Draw(context, 2, player)).Count(), 0);
        Yes("Turn 2 refreshes Pitting", pitting.CanActivate);
        var ordered = draw.Cards.Take(3).ToArray();
        choices.Preferred = ordered[2];
        await CardCmd.AutoPlay(context, recycle, creature.CombatState!.HittableEnemies.First());
        Yes("Catcher waits for a slot and takes exactly the requested card", ordered[2].Pile == hand && hand.Cards.Count == 5);
        Yes("Catcher leaves the other cards in order", draw.Cards.Take(2).SequenceEqual(ordered.Take(2)));
        int energy = state.Energy;
        await CardCmd.Discard(context, hand.Cards.ToArray());
        await EmptyCheck();
        Check("Empty after discard draws 3", hand.Cards.Count, 3);
        Check("Empty grants 1 energy", state.Energy, energy + 1);
        await CardCmd.Exhaust(context, hand.Cards[0], false);
        await CardCmd.Exhaust(context, hand.Cards[0], false);
        await CardCmd.Exhaust(context, hand.Cards[0], false);
        await EmptyCheck();
        Check("Exhaust also empties hand", hand.Cards.Count, 3);
        Check("Empty can retrigger the same turn", state.Energy, energy + 2);
        await CardPileCmd.RemoveFromCombat(hand.Cards.ToArray(), skipVisuals: true);
        await EmptyCheck();
        Check("Deletion also empties hand", hand.Cards.Count, 3);
        await CardCmd.DiscardAndDraw(context, hand.Cards.ToArray(), 1);
        energy = state.Energy;
        await EmptyCheck();
        Yes("No mid-effect Empty trigger if the effect refills the hand", state.Energy == energy && hand.Cards.Count == 1);
        await CardPileCmd.Add(hand.Cards.ToArray(), discard);
        var only = await Add<DefendIronclad>();
        await CardCmd.AutoPlay(context, only, null);
        Yes("Native play of the last card triggers Empty", hand.Cards.Count == 3 && state.Energy == energy + 1);
        var left = hand.Cards.ToArray();
        choices.Count = 0;
        await Advance(3);
        Yes("Can decline all retention", !left.Any(c => c.Pile == hand));
        Check("No Empty bonus on turn-end cleanup", state.Energy, state.MaxEnergy);
        Check("Turn 3 returns to normal hand draw", hand.Cards.Count, 5);
        Yes("Turn 3 still allows Pitting", pitting.CanActivate);
        choices.Count = 1;
        await pitting.Activate(context);
        Yes("Skipping turn 2 does not bank charges", !pitting.CanActivate);
        choices.Count = 0;
        await Advance(4);
        Yes("Pitting ends on turn 4", !pitting.CanActivate);

        var finalCard = hand.Cards.First();
        await CardPileCmd.RemoveFromCombat(state.AllCards.Where(c => c != finalCard).ToArray(), skipVisuals: true);
        finalCard.AddKeyword(CardKeyword.Ethereal);
        await Advance(5);
        Yes("No cards left after Ethereal cleanup", hand.IsEmpty && draw.IsEmpty && discard.IsEmpty);
        energy = state.Energy;
        await EmptyCheck();
        Check("An empty turn without a play gives no energy", state.Energy, energy);
        var deleteLast = await Add<DefendIronclad>();
        await CardPileCmd.RemoveFromCombat(deleteLast, skipVisuals: true);
        await EmptyCheck();
        await EmptyCheck();
        Yes("An undrawable empty hand gives energy only once", state.Energy == energy + 1 && hand.IsEmpty);
        await RelicCmd.Remove(empty);
        energy = state.Energy;
        await Add<DefendIronclad>(PileType.Draw);
        await CardPileCmd.Shuffle(context, player);
        Check("No bonus when nothing was recycled", state.Energy, energy);
        await Add<DefendIronclad>(PileType.Discard);
        await Add<DefendIronclad>(PileType.Discard);
        var originalDraw = (await CardPileCmd.Draw(context, 2, player)).ToArray();
        Check("Finish Line lets original draw finish first", originalDraw.Length, 2);
        Yes("Finish Line pays a separate bonus", hand.Cards.Count == 3 && state.Energy == energy + 1
            && hand.Cards.Take(2).SequenceEqual(originalDraw));
        await Add<DefendIronclad>(PileType.Discard);
        var last = await CardPileCmd.Draw(context, player);
        Yes("Last card consumed by the original draw, no bonus reshuffle", last != null && hand.Cards.Count == 4
            && draw.IsEmpty && discard.IsEmpty && state.Energy == energy + 2);
        await Add<DefendIronclad>(PileType.Discard);
        await CardPileCmd.Shuffle(context, player);
        Yes("Explicit shuffle outside a draw pays immediately", state.Energy == energy + 3 && hand.Cards.Count == 5);
    }
}
