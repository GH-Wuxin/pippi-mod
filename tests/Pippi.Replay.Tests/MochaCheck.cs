using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Ancients;
using MegaCrit.Sts2.Core.Entities.CardRewardAlternatives;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.RestSite;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Map;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Acts;
using MegaCrit.Sts2.Core.Models.Cards;
using MegaCrit.Sts2.Core.Models.Characters;
using MegaCrit.Sts2.Core.Models.Encounters;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Rewards;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Saves;
using MegaCrit.Sts2.Core.TestSupport;
using MegaCrit.Sts2.Core.Unlocks;
using MegaCrit.Sts2.Core.ValueProps;
using Pippi.PippiCode.Ancients;
using Pippi.PippiCode.Cards;
using PippiCharacter = Pippi.PippiCode.Character.Pippi;
using Stream = Pippi.PippiCode.Cards.Stream;

public static partial class ReplayCheck
{
    private static async Task VerifyMocha(NGame game, string suite, bool light)
    {
        SaveManager.Instance.Progress.MarkFtueAsComplete("shuffle_ftue");
        bool otherCharacter = suite is "classic-mocha-forced-other" or "classic-mocha-vanilla";
        bool forced = suite is not ("classic-mocha-pool" or "classic-mocha-vanilla");
        var assembly = typeof(PippiCharacter).Assembly;
        var setting = assembly.GetType("Pippi.PippiCode.Settings.PippiAudioSettings")!.GetProperty("PippiAncientsOnly")!;
        setting.SetValue(null, forced);
        var player = otherCharacter ? Player.CreateForNewRun<Ironclad>(UnlockState.all, 1)
            : Player.CreateForNewRun<PippiCharacter>(UnlockState.all, 1);
        string seed = System.Environment.GetEnvironmentVariable("PIPPI_REPLAY_SEED") ??
            (suite == "classic-mocha-pool" ? "TAIKO" : "MOCHA");
        await game.StartNewSingleplayerRun(player, false,
            [ModelDb.Act<Overgrowth>(), ModelDb.Act<Hive>(), ModelDb.Act<Glory>()], [],
            seed,
            light ? GameMode.Dread : GameMode.Standard, false, 0, null);
        var run = player.RunState;
        var manager = RunManager.Instance;
        Check("Ancient switch stored in new run", run.Modifiers.OfType<PippiAncientRules>().Count(), forced ? 1 : 0);
        var rules = ModelDb.Modifier<PippiAncientRules>();
        Check("Ancient toggle tooltip has localized text", rules.Title.Exists() && rules.Description.Exists() ? 1 : 0, 1);
        if (suite == "classic-mocha-vanilla")
        {
            Check("Other character with switch off keeps the vanilla ancients",
                run.Acts[0].Ancient is not ManiMari && run.Acts[1].Ancient is not Mocha ? 1 : 0, 1);
            return;
        }

        ReportLine("ACT TWO ancient " + run.Acts[1].Ancient.Id);
        Check("Act two rolls mocha", run.Acts[1].Ancient is Mocha ? 1 : 0, 1);
        if (forced)
        {
            Check("First two acts force Pippi ancients", run.Acts[0].Ancient is ManiMari && run.Acts[1].Ancient is Mocha ? 1 : 0, 1);
            Check("Act three forces Yuzu too", run.Acts[2].Ancient is Yuzu ? 1 : 0, 1);
        }
        if (run.Acts[1].Ancient is not Mocha)
            return;

        await manager.EnterAct(1, doTransition: false);
        if (run.CurrentRoom is not EventRoom { LocalMutableEvent: Mocha })
            await manager.EnterMapCoord(run.Map.StartingMapPoint.coord);
        var mocha = (Mocha)manager.EventSynchronizer.GetLocalEvent();
        Check("Native mocha room draws one gift per pool", mocha.CurrentOptions.Count(option => option.Relic is MochaRelic), 3);
        var restored = RunState.FromSerializable(manager.ToSave(null));
        Check("Selected mocha persists in native saves", restored.Acts[1].Ancient is Mocha ? 1 : 0, 1);
        Check("The native save retains the run's ancient setting", restored.Modifiers.OfType<PippiAncientRules>().Count(),
            forced ? 1 : 0);
        Check("mocha map ink loads", mocha.MapIcon.GetWidth(), 200);
        // Bancho's nine Act 4 gifts also inherit TwinRelic. They have their own art test.
        var ancientGifts = ModelDb.All.OfType<RelicModel>().Where(relic => relic is MochaRelic ||
            relic is TwinRelic and not Pippi.PippiCode.Act4.BanchoGift).ToArray();
        Check("All twenty-two relic textures load at the normal Pippi size",
            ancientGifts.Count(relic => GD.Load<Texture2D>(relic.PackedIconPath)?.GetWidth() == 94), 22);
        Check("First Pick uses the confirmed spelling", ModelDb.Relic<FirstPick>().Title.GetFormattedText() == "First Pick" ? 1 : 0, 1);
        if (!otherCharacter)
        {
            var dialogues = mocha.DialogueSet.CharacterDialogues[player.Character.Id.Entry];
            Check("mocha visit lengths match the confirmed dialogue", dialogues.Select(d => d.Lines.Count).SequenceEqual([1, 3, 3]) ? 1 : 0, 1);
        }
        var tree = (SceneTree)Engine.GetMainLoop();
        Check("mocha's chamber ambience plays", tree.Root.FindChild("MochaRoomTone", true, false) is AudioStreamPlayer { Playing: true } ? 1 : 0, 1);

        if (light && !otherCharacter)
        {
            await VerifyRevisedMocha(player, mocha, tree);
            return;
        }

        var choices = new Choices { Count = 1 };
        using var selector = manager.CardSelectorStack.UseSelector(player, choices);
        if (otherCharacter)
        {
            var gift = mocha.CurrentOptions[0].Relic!.Id;
            manager.EventSynchronizer.ChooseLocalOption(0);
            await manager.EventSynchronizer.AwaitPendingOptionTasks();
            Check("Another character can take a mocha gift", player.Relics.Count(relic => relic.Id == gift), 1);
            Check("Gift confirmation plays", tree.Root.FindChild("MochaRoomCue", true, false) is AudioStreamPlayer cue &&
                cue.Stream?.ResourcePath.EndsWith("/mocha_confirm.wav", StringComparison.Ordinal) == true ? 1 : 0, 1);
            return;
        }
        if (suite == "classic-mocha-pool")
            return;

        var original = player.Deck.Cards.ToArray();
        await RelicCmd.Obtain<ScoreSwap>(player);
        var replacements = player.Deck.Cards.Except(original).ToArray();
        Check("Swap replaces one card without changing deck size", player.Deck.Cards.Count, original.Length);
        Check("Swap adds exactly one new card", replacements.Length, 1);
        Check("Normal Swap upgrades the replacement", replacements.Single().IsUpgraded ? 1 : 0, 1);

        var tuningSource = player.Character.CardPool.AllCards.First(card => !card.EnergyCost.CostsX &&
            card.EnergyCost.GetWithModifiers(CostModifiers.None) >= 1 && card.Type == CardType.Skill);
        var tuned = run.CreateCard(tuningSource, player);
        await CardPileCmd.Add(tuned, PileType.Deck);
        int startingCost = tuned.EnergyCost.GetWithModifiers(CostModifiers.None);
        choices.Preferred = tuned;
        await RelicCmd.Obtain<Tuning>(player);
        Check("Tuning changes the permanent cost", tuned.EnergyCost.GetWithModifiers(CostModifiers.None), Math.Max(0, startingCost - 2));
        choices.Preferred = tuned;
        var firstPick = await RelicCmd.Obtain<FirstPick>(player);
        var saved = CardModel.FromSerializable(tuned.ToSerializable());
        Check("Tuning survives upgrading and saving", saved.EnergyCost.GetWithModifiers(CostModifiers.None), tuned.EnergyCost.GetWithModifiers(CostModifiers.None));
        Check("First Pick saves Innate", saved.Keywords.Contains(CardKeyword.Innate) ? 1 : 0, 1);
        var savedCopy = RoundTripDeckCopy(run, tuned);
        Check("A permanent card copy keeps Tuning after reloading", savedCopy.EnergyCost.GetWithModifiers(CostModifiers.None),
            tuned.EnergyCost.GetWithModifiers(CostModifiers.None));
        Check("A permanent card copy keeps First Pick Innate after reloading",
            savedCopy.Keywords.Contains(CardKeyword.Innate) ? 1 : 0, 1);

        choices.Count = 4;
        await RelicCmd.Obtain<Rehearsal>(player);
        var rest = RestSiteOption.Generate(player).Single(option => option.OptionId == "PIPPI_REHEARSAL");
        int hp = (int)player.Creature.CurrentHp;
        choices.Count = 0;
        Check("Cancelling Rehearsal consumes no camp action", await rest.OnSelect() ? 1 : 0, 0);
        Check("Cancelling Rehearsal spends no HP", (int)player.Creature.CurrentHp, hp);
        choices.Count = 4;
        int upgraded = player.Deck.Cards.Count(card => card.IsUpgraded);
        Check("Rehearsal rest option completes", await rest.OnSelect() ? 1 : 0, 1);
        Check("Rehearsal rest option spends 5 HP", (int)player.Creature.CurrentHp, hp - 5);
        Check("Rehearsal rest option uses the mode's limit", player.Deck.Cards.Count(card => card.IsUpgraded), upgraded + 4);
        int gold = player.Gold;
        await RelicCmd.Obtain<PerformanceFee>(player);
        Check("Performance fee pays on pickup", player.Gold - gold, 500);

        var sticks = await RelicCmd.Obtain<TwinSticks>(player);
        Check("Twin sticks give energy every turn", (int)sticks.ModifyMaxEnergy(player, 3), 5);
        var wallet = assembly.GetType("Pippi.PippiCode.Progression.PpWallet")!;
        var result = Activator.CreateInstance(assembly.GetType("Pippi.PippiCode.Progression.PpResult")!, "A", 100);
        int before = (int)AccessTools.Method(wallet, "Balance").Invoke(null, [player])!;
        AccessTools.Method(wallet, "Award").Invoke(null, [player, result]);
        Check("Twin sticks apply the pp rate to a real award",
            (int)AccessTools.Method(wallet, "Balance").Invoke(null, [player])! - before, 100);
        int afterAward = (int)AccessTools.Method(wallet, "Balance").Invoke(null, [player])!;
        AccessTools.Method(wallet, "Refund").Invoke(null, [player, 25]);
        Check("Twin sticks preserve the full pp amount of a refund",
            (int)AccessTools.Method(wallet, "Balance").Invoke(null, [player])! - afterAward, 25);

        int maxHp = (int)player.Creature.MaxHp;
        var kiai = await RelicCmd.Obtain<Kiai>(player);
        Check("Kiai pays its maximum HP cost", (int)player.Creature.MaxHp, maxHp - 8);
        await RelicCmd.Obtain<DonKat>(player);
        await RelicCmd.Obtain<BigNote>(player);
        var roll = await RelicCmd.Obtain<DrumRoll>(player);

        await manager.EnterRoomDebug(RoomType.Monster, MapPointType.Monster, ModelDb.Encounter<BowlbugsWeak>().ToMutable(), false);
        await WaitFor(() => CombatManager.Instance.IsInProgress && player.PlayerCombatState?.Hand.Cards.Count > 0, "mocha combat");
        Check("First Pick opening draw by mode", (int)firstPick.ModifyHandDraw(player, 5), 8);
        var rewards = new RewardsSet(player).EmptyForRoom(run.CurrentRoom!)
            .WithCustomRewards([new GoldReward(41, player), new GoldReward(10, player, true)]);
        await rewards.GenerateWithoutOffering();
        Check("Performance fee uses the native reward generation path",
            rewards.Rewards.OfType<GoldReward>().Sum(reward => reward.Amount), 30);
        await rewards.GenerateWithoutOffering();
        Check("Reopening generated rewards keeps the same gold total",
            rewards.Rewards.OfType<GoldReward>().Sum(reward => reward.Amount), 30);

        var context = new BlockingPlayerChoiceContext();
        // Isolate the five-card relic sequence from Knowledge Demon's play limit.
        if (player.Creature.HasPower<SlothPower>())
        {
            ReportLine("QA removed Sloth after the Dread lobby and gift checks");
            await PowerCmd.Remove<SlothPower>(player.Creature);
        }
        async Task Auto<T>(int replay = 0) where T : CardModel
        {
            var combat = player.Creature.CombatState!;
            var card = combat.CreateCard<T>(player);
            card.BaseReplayCount = replay;
            await CardPileCmd.AddGeneratedCardToCombat(card, PileType.Draw, player);
            await CardCmd.AutoPlay(context, card, card.Type == CardType.Attack ? combat.HittableEnemies.First() : null);
            Check("Relic probe card resolved "+card.Id.Entry,
                CombatManager.Instance.History.CardPlaysStarted.Any(e=>e.CardPlay.Card==card)?1:0,1);
        }

        await Auto<DefendIronclad>(replay: 1);
        Check("Replay counts as another Skill for Big Note", player.Creature.GetPowerAmount<ArtifactPower>(), 1);
        Check("Replay counts as two beats for Drumroll", roll.DisplayAmount, 2);

        PlayerCmd.EndTurn(player, canBackOut: false);
        await WaitFor(() => player.PlayerCombatState is { TurnNumber: 2, Phase: PlayerTurnPhase.Play }, "mocha turn two");
        Check("Kiai applies the attack multiplier on turn two", (int)(100m * kiai.ModifyDamageMultiplicative(null, 10,
            ValueProp.Move, player.Creature, ModelDb.Card<StrikeIronclad>(), null)), 150);
        var hand = player.PlayerCombatState!.Hand;
        await CardPileCmd.Add(hand.Cards.ToArray(), PileType.Discard);
        int cardsInHand = hand.Cards.Count;
        int energy = player.PlayerCombatState!.Energy;
        await Auto<StrikeIronclad>();
        Check("Drumroll carries the first two beats across turns", roll.DisplayAmount, 3);
        Check("Third beat grants the mode's Drumroll energy", player.PlayerCombatState.Energy - energy, 4);
        Check("Third beat draws the mode's Drumroll cards", hand.Cards.Count - cardsInHand, 4);

        energy = player.PlayerCombatState.Energy;
        cardsInHand = hand.Cards.Count;
        int block = player.Creature.Block;
        await Auto<DefendIronclad>();
        Check("Don Kat grants Energy after a new pair", player.PlayerCombatState.Energy - energy, 1);
        Check("Don Kat draws the mode's cards after a new pair", hand.Cards.Count - cardsInHand, 2);
        int blockWithDonKat = player.Creature.Block - block;

        await Auto<Inflame>();
        block = player.Creature.Block;
        await Auto<DefendIronclad>();
        int plainDefend = player.Creature.Block - block;
        Check("Normal Don Kat does not grant bonus Block", blockWithDonKat - plainDefend, 0);
        int artifact = player.Creature.GetPowerAmount<ArtifactPower>();
        block = player.Creature.Block;
        await Auto<DefendIronclad>();
        Check("A Power interrupts consecutive Skills for Big Note", player.Creature.Block - block - plainDefend, 20);
        Check("Large skill note applies the mode's Artifact limit", player.Creature.GetPowerAmount<ArtifactPower>(), artifact + 1);
    }

    private static async Task VerifyRevisedMocha(Player player, Mocha mocha, SceneTree tree)
    {
        var run = player.RunState;
        var manager = RunManager.Instance;

        var dialogues = mocha.DialogueSet.CharacterDialogues[player.Character.Id.Entry];
        for (int index = 1; index <= 2; index++)
            Check("Mocha visit " + index + " alternates between mocha and Pippi",
                dialogues[index].Lines.Select(line => line.Speaker).SequenceEqual([
                    AncientDialogueSpeaker.Ancient, AncientDialogueSpeaker.Character, AncientDialogueSpeaker.Ancient]) ? 1 : 0, 1);
        foreach (int previousVisits in new[] { 1, 2, 5 })
        {
            var eligible = mocha.DialogueSet.GetValidDialogues(player.Character.Id, previousVisits, previousVisits,
                allowAnyCharacterDialogues: true).ToArray();
            Check("Native Mocha dialogue after " + previousVisits + " visits",
                eligible.Length == 1 && eligible[0] == dialogues[Math.Min(2, previousVisits)] ? 1 : 0, 1);
        }

        // The middle pool never offers the two deck-editing gifts under test.
        var gift = mocha.CurrentOptions[1].Relic!;
        Check("Mocha's beat gift stays in the second pool", gift is DonKat or BigNote or DrumRoll ? 1 : 0, 1);
        manager.EventSynchronizer.ChooseLocalOption(1);
        await manager.EventSynchronizer.AwaitPendingOptionTasks();
        Check("Mocha finishes dialogue and awards the selected gift",
            mocha.IsFinished && player.Relics.OfType<MochaRelic>().Single().Id == gift.Id ? 1 : 0, 1);
        Check("Mocha plays its native gift confirmation",
            tree.Root.FindChild("MochaRoomCue", true, false) is AudioStreamPlayer cue &&
            cue.Stream?.ResourcePath.EndsWith("/mocha_confirm.wav", StringComparison.Ordinal) == true ? 1 : 0, 1);

        var upgraded = player.Deck.Cards.OfType<StrikePippi>().First();
        var defendStarter = player.Deck.Cards.OfType<DefendPippi>().First();
        var uncommon = run.CreateCard(ModelDb.Card<NoTitle>(), player);
        CardCmd.Upgrade(upgraded);
        await CardPileCmd.Add(uncommon, PileType.Deck);
        var originals = new CardModel[] { upgraded, defendStarter, uncommon };
        var deckBefore = player.Deck.Cards.ToArray();

        var scoreChoices = new MochaDeckChoices(originals);
        using (manager.CardSelectorStack.UseSelector(player, scoreChoices))
            await RelicCmd.Obtain<ScoreSwap>(player);
        Check("New Score offers one selector with a maximum of 3 cards",
            scoreChoices.Limits.SequenceEqual([(0, 3)]) ? 1 : 0, 1);
        Check("New Score replaces the 3 selected cards and no others",
            deckBefore.Except(player.Deck.Cards).ToHashSet().SetEquals(originals) &&
            deckBefore.Length == player.Deck.Cards.Count ? 1 : 0, 1);
        var replacement = player.Deck.Cards.Except(deckBefore).ToArray();
        Check("All 3 replacements are actual Beatmap cards", replacement.OfType<BeatmapCard>().Count(), 3);
        Check("New Score changes Basic strike/defend into Common Beatmaps and keeps other rarities and upgrades",
            replacement.Select(card => (card.Rarity, card.IsUpgraded)).Order()
                .SequenceEqual(originals.Select(card => (card.Rarity == CardRarity.Basic ? CardRarity.Common : card.Rarity, card.IsUpgraded)).Order()) ? 1 : 0, 1);
        Check("New Score excludes every starter and the same uncommon card",
            replacement.All(card => card.Rarity != CardRarity.Basic && card.Id != uncommon.Id) ? 1 : 0, 1);
        foreach (var chart in replacement)
        {
            var reloaded = CardModel.FromSerializable(chart.ToSerializable());
            Check("The transformed Beatmap and its upgrade survive serialization",
                reloaded.Id == chart.Id && reloaded is BeatmapCard && reloaded.IsUpgraded == chart.IsUpgraded ? 1 : 0, 1);
        }

        var strike = player.Deck.Cards.OfType<StrikePippi>().First();
        var defend = player.Deck.Cards.OfType<DefendPippi>().First();
        var firstPickChoices = new MochaDeckChoices([strike, defend], [defend]);
        FirstPick firstPick;
        using (manager.CardSelectorStack.UseSelector(player, firstPickChoices))
            firstPick = await RelicCmd.Obtain<FirstPick>(player);
        Check("First Pick limits its Innate choice to 2 and then asks to upgrade 1",
            firstPickChoices.Limits.SequenceEqual([(0, 2), (1, 1)]) ? 1 : 0, 1);
        Check("First Pick limits its second selector to the two Innate targets",
            firstPickChoices.Pools[1].ToHashSet().SetEquals([strike, defend]) ? 1 : 0, 1);
        Check("Both First Pick cards gain Innate, only the selected one upgrades",
            strike.Keywords.Contains(CardKeyword.Innate) && defend.Keywords.Contains(CardKeyword.Innate) &&
            !strike.IsUpgraded && defend.IsUpgraded ? 1 : 0, 1);
        foreach (var card in new CardModel[] { strike, defend })
        {
            var reloaded = CardModel.FromSerializable(card.ToSerializable());
            Check("First Pick keeps Innate and upgrade after reloading " + card.Id.Entry,
                reloaded.Keywords.Contains(CardKeyword.Innate) && reloaded.IsUpgraded == card.IsUpgraded ? 1 : 0, 1);
            Check("A permanent copy retains First Pick Innate " + card.Id.Entry,
                RoundTripDeckCopy(run, card).Keywords.Contains(CardKeyword.Innate) ? 1 : 0, 1);
        }

        var restored = RunState.FromSerializable(manager.ToSave(null)).Players.Single();
        Check("Mocha's chosen and deck-editing gifts survive native run serialization",
            restored.Relics.Count(relic => relic.Id == gift.Id || relic is FirstPick or ScoreSwap), 3);
        Check("Both newly Innate starters survive the native run save",
            restored.Deck.Cards.Count(card => card is (StrikePippi or DefendPippi) && card.Keywords.Contains(CardKeyword.Innate)), 2);
        Check("Native run save preserves the one upgraded First Pick starter",
            restored.Deck.Cards.Count(card => card is (StrikePippi or DefendPippi) && card.Keywords.Contains(CardKeyword.Innate) && card.IsUpgraded), 1);

        // Dread's Knowledge Demon asks for Sloth or Amnesia before the first draw.
        // Let the headless test answer that native prompt instead of waiting indefinitely.
        using var openingChoice = manager.CardSelectorStack.UseSelector(player, new Choices { Count = 1 });
        await manager.EnterRoomDebug(RoomType.Monster, MapPointType.Monster, ModelDb.Encounter<BowlbugsWeak>().ToMutable(), false);
        try
        {
            await WaitFor(() => CombatManager.Instance.IsInProgress &&
                player.PlayerCombatState is { TurnNumber: 1, Phase: PlayerTurnPhase.Play }, "Mocha first hand");
        }
        catch (TimeoutException)
        {
            var combat = player.PlayerCombatState;
            ReportLine($"Mocha combat state: active={CombatManager.Instance.IsInProgress}, turn={combat?.TurnNumber}, " +
                $"phase={combat?.Phase}, hand={combat?.Hand.Cards.Count}, draw={combat?.DrawPile.Cards.Count}");
            throw;
        }
        Check("First Pick's two selected originals appear in the actual first hand",
            player.PlayerCombatState!.Hand.Cards.Count(card => card.DeckVersion == strike || card.DeckVersion == defend), 2);
        Check("First Pick no longer grants extra Light draw", (int)firstPick.ModifyHandDraw(player, 5), 5);
    }

    private sealed class MochaDeckChoices(params CardModel[][] expected) : ICardSelector
    {
        internal List<(int Min, int Max)> Limits { get; } = [];
        internal List<CardModel[]> Pools { get; } = [];

        public Task<IEnumerable<CardModel>> GetSelectedCards(IEnumerable<CardModel> cards, int min, int max)
        {
            var pool = cards.ToArray();
            var selected = expected[Pools.Count];
            if (selected.Length < min || selected.Length > max || selected.Any(card => !pool.Contains(card)))
                throw new InvalidOperationException("The relic did not offer the required fixture cards");
            Pools.Add(pool);
            Limits.Add((min, max));
            return Task.FromResult<IEnumerable<CardModel>>(selected);
        }

        public CardRewardSelection GetSelectedCardReward(IReadOnlyList<CardCreationResult> cards,
            IReadOnlyList<CardRewardAlternative> alternatives) => throw new InvalidOperationException("Unexpected relic reward selector");
    }

    private static CardModel RoundTripDeckCopy(IRunState run, CardModel original)
    {
        var copy = run.CloneCard(original);
        try
        {
            return CardModel.FromSerializable(copy.ToSerializable());
        }
        finally
        {
            run.RemoveCard(copy);
        }
    }
}
