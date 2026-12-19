using HarmonyLib;
using MegaCrit.Sts2.Core.Nodes.Screens.CardSelection;
using MegaCrit.Sts2.Core.Nodes.Screens.Overlays;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Potions;
using MegaCrit.Sts2.Core.Factories;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.PotionPools;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Random;
using MegaCrit.Sts2.Core.Runs;
using Pippi.PippiCode.Cards;
using Pippi.PippiCode.Potions;
using Pippi.PippiCode.Powers;
using Pippi.PippiCode.Relics;

public static partial class ReplayCheck
{
    private sealed partial class CombatCheck
    {
        // light-r3-potions, normal-r3-potions, light-r3-potions-wooting, light-r3-potions-grid, light-r3-potions-pair.
        // Use an English profile with light-english-r3-potions for the second locale.
        internal async Task VerifyR3Potions(string suite, bool light)
        {
            await WaitFor(() => State.Phase == PlayerTurnPhase.Play, "potion fixture");
            void Yes(string label, bool ok) => Check(label, ok ? 1 : 0, 1);
            int Cost(CardModel card) => card.EnergyCost.GetWithModifiers(CostModifiers.All);
            bool zh = LocManager.Instance.Language == "zhs";
            Yes("Potion locale", zh != suite.Contains("-english-"));
            var options = PotionFactory.GetPotionOptions(player).ToArray();
            var registered = ModelDb.AllPotions.OfType<PippiPotion>().ToArray();
            Check("Pippi catalog IDs", registered.Select(p => p.Id).Distinct().Count(), 3);
            Check("Pippi in current reward options", options.OfType<PippiPotion>().Count(), 3);
            var shared = ModelDb.PotionPool<SharedPotionPool>().GetUnlockedPotions(player.UnlockState).ToArray();
            Check("No Pippi potion in shared pool", shared.OfType<PippiPotion>().Count(), 0);
            Check("All shared options preserved", shared.Except(options).Count(), 0);
            foreach (var p in registered)
            {
                string id = p.Id.Entry;
                string title = p.Title.GetFormattedText();
                string desc = p.DynamicDescription.GetFormattedText();
                ReportLine($"{id} {title}: {desc}");
                Yes(id + " has real title and formatted description",
                    p.Title.Exists() && p.DynamicDescription.Exists() && !desc.Contains('{') && desc.Length > 5);
                Yes(id + " character pool", p.Pool == player.Character.PotionPool);
                Yes(id + " self in combat only", p.TargetType == TargetType.Self && p.Usage == PotionUsage.CombatOnly);
                string file = p switch
                {
                    Special727 => "special727.png",
                    WelcomeToOsu => "welcome_to_osu.png",
                    OsuDirect => "osu_direct.png",
                    _ => throw new InvalidOperationException(id)
                };
                Yes(id + " inventory art", p.ImagePath.EndsWith("/potions/" + file) && p.Image != null);
                Yes(id + " outline art", p.OutlinePath?.EndsWith("/potions/outline/" + file) == true && p.Outline != null);
                Yes(id + " lab art", p.LargeImagePath == p.ImagePath && p.LargeImage != null);
                Yes(id + " tooltip", p.HoverTips.Any());
                var restored = PotionModel.FromSerializable(p.ToMutable().ToSerializable(0));
                restored.Owner = player;
                Yes(id + " save round trip", restored.GetType() == p.GetType());
                Yes(id + " mode gate", restored.PassesCustomUsabilityCheck);
            }
            var special = ModelDb.Potion<Special727>();
            var welcome = ModelDb.Potion<WelcomeToOsu>();
            var direct = ModelDb.Potion<OsuDirect>();
            Yes("727 common, printed gains", special.Rarity == PotionRarity.Common &&
                special.DynamicDescription.GetFormattedText().Contains("120") &&
                special.DynamicDescription.GetFormattedText().Contains("200"));
            Yes("Welcome uncommon, printed copies", welcome.Rarity == PotionRarity.Uncommon &&
                welcome.DynamicDescription.GetFormattedText().Contains("2") &&
                welcome.DynamicDescription.GetFormattedText().Contains("new beginnings"));
            Yes("direct rare, prompt", direct.Rarity == PotionRarity.Rare &&
                direct.SelectionScreenPrompt.Exists() && !direct.SelectionScreenPrompt.GetFormattedText().Contains('{'));

            // Keep the normal rarity roll, excluding only shared items to cover the
            // three private slots without advancing a single live gameplay RNG.
            var rng = new Rng(727, "pippi-potion-qa");
            Check("Native out-of-combat rolls", Enumerable.Range(0, 100)
                .Select(_ => PotionFactory.CreateRandomPotionOutOfCombat(player, rng, shared).Id).Distinct().Count(), 3);
            Check("Native combat rolls", Enumerable.Range(0, 100)
                .Select(_ => PotionFactory.CreateRandomPotionInCombat(player, rng, shared).Id).Distinct().Count(), 3);

            async Task Drink<T>() where T : PippiPotion
            {
                var result = await PotionCmd.TryToProcure<T>(player);
                if (!result.success || result.potion is not T p || !p.PassesCustomUsabilityCheck)
                    throw new InvalidOperationException("Cannot procure/use " + typeof(T).Name);
                p.EnqueueManualUse(Owner);
                await WaitFor(() => p.HasBeenRemovedFromState &&
                    RunManager.Instance.ActionExecutor.CurrentlyRunningAction == null, "finish " + p.Id);
            }

            if (!light)
            {
                await RelicCmd.Obtain<WootingKeyboard>(player);
                int openingEnergy = State.Energy, openingBpm = Bpm;
                await Drink<Special727>();
                Check("Normal drink floors BPM", Bpm, 727);
                Check("Normal drink floors Combo", ComboAmount, 727);
                Check("Bulk crossing all hundreds", State.Energy-openingEnergy,7-openingBpm/100);
                await Drink<Special727>();
                Check("Do not lower high resources", Bpm,847);
                Check("Second combo increment", ComboAmount,927);
                await EmptyHand();
                var deck = player.Deck.Cards.ToArray();
                await Drink<WelcomeToOsu>();
                var created = CombatManager.Instance.History.CardPlaysStarted.Select(e=>e.CardPlay)
                    .Where(p=>p.Card is NewBeginnings && p.IsAutoPlay).Select(p=>p.Card).Distinct().ToArray();
                Check("Both generated tutorials actually autoplayed", created.Length, 2);
                Yes("Upgraded exhausted disconnected tutorials", created.All(c=>c.IsUpgraded && c.DeckVersion==null && c.Pile?.Type==PileType.Exhaust));
                await EmptyHand();
                var source = player.Deck.Cards.OfType<StrikePippi>().First(c=>!c.IsUpgraded);
                choices.Preferred=source;
                await Drink<OsuDirect>();
                var copies=State.Hand.Cards.OfType<StrikePippi>().ToArray();
                Check("Two copies actually generated",copies.Length,2);
                Yes("Copies upgraded, disconnected and free", copies.All(c=>c.IsUpgraded && c.DeckVersion==null && c.EnergyCost.GetWithModifiers(CostModifiers.Local)==0));
                Yes("Original card and permanent deck untouched",!source.IsUpgraded && player.Deck.Cards.SequenceEqual(deck));
                if(suite.EndsWith("-pair"))
                {
                    Check("Native offline seats",Combat.Players.Count,2);
                    var foreign=Combat.Players.Single(p=>p!=player);
                    Yes("Non-Pippi has no Pippi potions", !PotionFactory.GetPotionOptions(foreign).OfType<PippiPotion>().Any());
                    Yes("Foreign player received no tutorial or duplicate",!PileType.Hand.GetPile(foreign).Cards.Any(c=>c is PippiCard));
                    Yes("Foreign player did not inherit the owner's meters",!foreign.Creature.HasPower<BpmPower>() && !foreign.Creature.HasPower<ComboPower>());
                }
                return;
            }
            if (suite.EndsWith("-pair"))
            {
                // The harness adds a local Ironclad seat. This checks ownership
                // boundaries; it is not a two-machine network transport test.
                Check("Two offline seats", Combat.Players.Count, 2);
                var ally = Combat.Players.Single(p => p != player);
                Check("No Light potion in ally's options", PotionFactory.GetPotionOptions(ally).OfType<PippiPotion>().Count(), 0);
                var allyHand = PileType.Hand.GetPile(ally).Cards.ToArray();
                var allyDeck = ally.Deck.Cards.ToArray();
                var source = player.Deck.Cards.OfType<StrikePippi>().First();
                var ownDeck = player.Deck.Cards.ToArray();
                await EmptyHand();
                await Drink<Special727>();
                Yes("727 affects drinker only", Bpm == 260 && ComboAmount == 220 &&
                    !ally.Creature.HasPower<BpmPower>() && !ally.Creature.HasPower<ComboPower>());
                await Drink<WelcomeToOsu>();
                Yes("Two upgraded tutorials for drinker only", State.Hand.Cards.Count == 2 &&
                    State.Hand.Cards.All(c => c is NewBeginnings && c.IsUpgraded && c.Owner == player));
                choices.Preferred = source;
                await Drink<OsuDirect>();
                Yes("Only drinker's deck was offered", choices.LastPool == ownDeck.Length &&
                    choices.Preferred == null && choices.LastLimit == 1);
                Yes("Only drinker receives the copy", State.Hand.Cards.Count == 3 &&
                    State.Hand.Cards.Single(c => c is StrikePippi) is { DeckVersion: null } copy &&
                    copy.Owner == player && copy != source);
                Yes("Both decks and ally's hand untouched", player.Deck.Cards.SequenceEqual(ownDeck) &&
                    ally.Deck.Cards.SequenceEqual(allyDeck) && PileType.Hand.GetPile(ally).Cards.SequenceEqual(allyHand));
                return;
            }

            if (suite.EndsWith("-grid"))
            {
                // Bypass only this test fixture's automatic selector to exercise the
                // actual native modal, identity mapping, and action pause/resume.
                using var native = RunManager.Instance.CardSelectorStack.PushSelector(player, null!);
                var deck = player.Deck.Cards.ToArray();
                var target = deck.OfType<StrikePippi>().Last();
                CardCmd.Upgrade(target);
                var temp = await Add<NoFailMod>();
                var hand = State.Hand.Cards.ToArray();
                var potion = await PotionCmd.TryToProcure<OsuDirect>(player);
                if (!potion.success) throw new InvalidOperationException("Cannot procure osu!direct");
                potion.potion!.EnqueueManualUse(Owner);
                var overlay = NOverlayStack.Instance!;
                await WaitFor(() => overlay.Peek() is NSimpleCardSelectScreen, "osu!direct native grid");
                var grid = (NSimpleCardSelectScreen)overlay.Peek()!;
                var shown = (IReadOnlyList<CardModel>)AccessTools.Field(grid.GetType(), "_cards").GetValue(grid)!;
                Yes("Native picker contains permanent deck only", shown.SequenceEqual(deck) && !shown.Contains(temp));
                Yes("Select an upgraded duplicate by its actual instance", shown.Contains(target) && target.IsUpgraded);
                AccessTools.Method(grid.GetType(), "OnCardClicked").Invoke(grid, [target]);
                await WaitFor(() => overlay.Peek() != grid && State.Hand.Cards.Count == hand.Length + 1 &&
                    RunManager.Instance.ActionExecutor.CurrentlyRunningAction == null, "native selection resume");
                var result = State.Hand.Cards.Except(hand).Single();
                Yes("Native choice copied the exact duplicate", result is StrikePippi && result.IsUpgraded &&
                    result.DeckVersion == null && result != target && player.Deck.Cards.SequenceEqual(deck));
                return;
            }

            bool wooting = suite.EndsWith("-wooting");
            if (wooting) await RelicCmd.Obtain<WootingKeyboard>(player);
            int energy = State.Energy;
            Check("Opening tempo", Bpm, 140);
            Check("Opening combo", ComboAmount, 20);
            await Drink<Special727>();
            Check("727 BPM", Bpm, 260);
            Check("727 Combo", ComboAmount, 220);
            Check("727 Dexterity", Owner.GetPowerAmount<DexterityPower>(), 1);
            Check("727 Strength", Owner.GetPowerAmount<StrengthPower>(), 1);
            Check("727 energy / keyboard", State.Energy, energy + (wooting ? 1 : 0));
            await Drink<Special727>();
            Check("727 no second crossing from 260", State.Energy, energy + (wooting ? 1 : 0));
            if (wooting) return;

            var initialDeck = player.Deck.Cards.ToArray();
            await EmptyHand();
            int beforeBpm = Bpm;
            int beforeCombo = ComboAmount;
            int block = Owner.Block;
            await Drink<WelcomeToOsu>();
            var tutorials = State.Hand.Cards.OfType<NewBeginnings>().ToArray();
            Check("Two distinct generated tutorials", tutorials.Distinct().Count(), 2);
            Yes("Tutorials upgraded, 0 cost, not played", tutorials.All(c => c.IsUpgraded && Cost(c) == 0 &&
                c.DeckVersion is null && Plays(c) == 0 && c.DynamicVars.Cards.IntValue == 2));
            Check("Drinking not playing: BPM", Bpm, beforeBpm);
            Check("Drinking not playing: Combo", ComboAmount, beforeCombo);
            foreach (var c in tutorials)
            {
                int hand = State.Hand.Cards.Count;
                await ManualBalance(c);
                Check("Played tutorial draws 2", State.Hand.Cards.Count, hand + 1);
                Yes("Tutorial exhausts", c.Pile?.Type == PileType.Exhaust);
            }
            Check("Same song gives no switch block", Owner.Block, block);
            Check("Both tutorial skills give regular BPM", Bpm, beforeBpm + 10);
            Check("No energy spent", State.Energy, energy);
            Yes("Tutorials never enter permanent deck", player.Deck.Cards.SequenceEqual(initialDeck));

            async Task<CardModel> CopyFromDeck(CardModel permanent)
            {
                var deck = player.Deck.Cards.ToArray();
                int requests = choices.Requests;
                int en = State.Energy, combo = ComboAmount, tempo = Bpm;
                var oldHand = State.Hand.Cards.ToArray();
                choices.Preferred = permanent;
                await Drink<OsuDirect>();
                Check("One synchronized selection", choices.Requests - requests, 1);
                Check("Pool contains exactly the current deck", choices.LastPool, deck.Length);
                Yes("Chosen source exists", choices.Preferred == null && choices.LastLimit == 1);
                Yes("Original permanent cards/order preserved", player.Deck.Cards.SequenceEqual(deck));
                Yes("No resource cost for copying", en == State.Energy && combo == ComboAmount && tempo == Bpm);
                var copy = State.Hand.Cards.Except(oldHand).Single();
                Yes("Fresh combat-only copy", copy.Id == permanent.Id && copy != permanent &&
                    copy.DeckVersion is null && copy.CombatState == Combat && Plays(copy) == 0);
                return copy;
            }

            // Upgrade only this combat version, not its permanent source.
            await EmptyHand();
            var existing = CardPile.GetCards(player, PileType.Draw, PileType.Discard)
                .OfType<NewBeginnings>().Single(c => c.DeckVersion != null);
            CardCmd.Upgrade(existing);
            await CardPileCmd.Add(existing, PileType.Hand);
            await ManualBalance(existing);
            var baseCopy = await CopyFromDeck(existing.DeckVersion!);
            Yes("Exhausted original stays, temporary upgrade not copied",
                existing.Pile?.Type == PileType.Exhaust && existing.IsUpgraded && !baseCopy.IsUpgraded);

            // Model a real upgraded No Fail in both scopes, then actually play it.
            await EmptyHand();
            var noFail = player.RunState.CreateCard<NoFailMod>(player);
            CardCmd.Upgrade(noFail);
            await CardPileCmd.Add(noFail, PileType.Deck);
            var original = Combat.CloneCard(noFail);
            original.DeckVersion = noFail;
            await CardPileCmd.AddGeneratedCardToCombat(original, PileType.Hand, player);
            await ManualBalance(original);
            Yes("Deletion removes only battle instance", original.Pile is null && player.Deck.Cards.Contains(noFail));
            var recovered = await CopyFromDeck(noFail);
            Yes("Deleted No Fail+ recovered at regular cost", recovered.IsUpgraded && Cost(recovered) == 1);
            int beforePlay = State.Energy;
            await ManualBalance(recovered);
            Check("Pay normally to replay copy", State.Energy, beforePlay - 1);
            Yes("Copy deletes again without purging deck", recovered.Pile is null && player.Deck.Cards.Contains(noFail));
            await CardPileCmd.RemoveFromDeck(noFail, showPreview: false);
            await EmptyHand();
            var other = CardPile.GetCards(player, PileType.Draw, PileType.Discard)
                .First(c => c.DeckVersion is not null);
            var oldPile = other.Pile;
            await CopyFromDeck(other.DeckVersion!);
            Yes("Source left in place; permanent removal respected",
                other.Pile == oldPile && player.Deck.Cards.SequenceEqual(initialDeck));

            while (State.Hand.Cards.Count < CardPile.MaxCardsInHand - 1) await Add<DefendPippi>();
            int discard = PileType.Discard.GetPile(player).Cards.Count;
            await Drink<WelcomeToOsu>();
            Check("Respect standard hand size", State.Hand.Cards.Count, CardPile.MaxCardsInHand);
            Check("Overflow to discard", PileType.Discard.GetPile(player).Cards.Count, discard + 1);
            await PowerCmd.ModifyAmount(_context, Owner.GetPower<BpmPower>()!, 550 - Bpm, Owner, null);
            SetReviewedCombo(850);
            await Drink<Special727>();
            Check("727 caps BPM", Bpm, 600);
            Check("727 unlocks hand speed", Owner.GetPowerAmount<HandSpeedPower>(), 1);
            Check("727 unlocks Full Combo", Owner.GetPowerAmount<FullComboPower>(), 1);
            SetReviewedCombo(9900);
            await Drink<Special727>();
            Check("727 caps Combo", ComboAmount, 10000);
            Check("No duplicate Dex", Owner.GetPowerAmount<DexterityPower>(), 1);
            Check("No duplicate Str", Owner.GetPowerAmount<StrengthPower>(), 1);
            Check("No duplicate hand speed", Owner.GetPowerAmount<HandSpeedPower>(), 1);
            Check("No duplicate FC", Owner.GetPowerAmount<FullComboPower>(), 1);
        }
    }
}
