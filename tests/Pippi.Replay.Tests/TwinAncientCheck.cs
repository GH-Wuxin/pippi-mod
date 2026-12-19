using BaseLib.Utils;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Combat.History.Entries;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Ancients;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Map;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Acts;
using MegaCrit.Sts2.Core.Models.Characters;
using MegaCrit.Sts2.Core.Models.Cards;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Models.Encounters;
using MegaCrit.Sts2.Core.Multiplayer;
using MegaCrit.Sts2.Core.Nodes.Events;
using MegaCrit.Sts2.Core.Nodes.Screens.Map;
using MegaCrit.Sts2.Core.Rewards;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Unlocks;
using MegaCrit.Sts2.Core.ValueProps;
using Pippi.PippiCode.Ancients;
using Pippi.PippiCode.Cards;
using Pippi.PippiCode.Character;
using Pippi.PippiCode.Powers;
using PippiCharacter = Pippi.PippiCode.Character.Pippi;

public static partial class ReplayCheck
{
    private static string OpeningSeed(bool twins)
    {
        var roll = AccessTools.DeclaredMethod(typeof(ManiMari), "RollsTwins");
        return Enumerable.Range(0, 100).Select(index => "TWINS" + index).First(seed =>
            (bool)roll.Invoke(null, [new RunRngSet(seed).Seed])! == twins);
    }

    private static async Task VerifyMixedTwins()
    {
        var pippi = Player.CreateForNewRun<PippiCharacter>(UnlockState.all, 1);
        var ironclad = Player.CreateForNewRun<Ironclad>(UnlockState.all, 2);
        var run = RunState.CreateForNewRun([pippi, ironclad],
            [ModelDb.Act<Overgrowth>().ToMutable(), ModelDb.Act<Hive>().ToMutable(), ModelDb.Act<Glory>().ToMutable()],
            [ModelDb.Modifier<PippiLightRules>().ToMutable()], GameMode.Dread, false, 0, OpeningSeed(true));
        var manager = RunManager.Instance;
        manager.SetUpTest(run, new NetSingleplayerGameService());
        manager.GenerateRooms();
        Check("Mixed party rolls the twins", run.Act.Ancient is ManiMari ? 1 : 0, 1);
        manager.EventSynchronizer.BeginEvent(run.Act.Ancient);
        await WaitFor(() => manager.EventSynchronizer.Events.All(e => e.CurrentOptions.Count == 3), "Mixed twin options");
        foreach (var player in run.Players)
        {
            var e = manager.EventSynchronizer.GetEventForPlayer(player);
            Check("Mixed player sees three twin gifts", e is ManiMari ? e.CurrentOptions.Count(o => o.Relic is TwinRelic) : 0, 3);
            bool usesRhythm = player == pippi;
            Check("7k eligibility follows the recipient",
                ModelDb.Relic<SevenKey>().IsAllowedAtNeow(player) == usesRhythm ? 1 : 0, 1);
            var offer = AccessTools.Method(typeof(EventModel), "RelicOption", [typeof(RelicModel), typeof(Func<Task>), typeof(string)]);
            foreach (var relic in new RelicModel[]
            {
                ModelDb.Relic<MagneticSwitch>(), ModelDb.Relic<Stacking>(),
                ModelDb.Relic<JudgmentLine>(), ModelDb.Relic<PracticeTicket>(),
                ModelDb.Relic<FourKey>(), ModelDb.Relic<LongNote>(), ModelDb.Relic<MissingKeys>()
            })
            {
                var option = (MegaCrit.Sts2.Core.Events.EventOption)offer.Invoke(e, [relic.ToMutable(), null, "INITIAL"])!;
                string preview = option.Description.GetFormattedText();
                var expected = new LocString("relics", relic.Id.Entry + (usesRhythm ? ".description.light" : ".description.other.light"));
                Check($"{relic.Id} uses the recipient's Light preview ({player.Character.Id})",
                    expected.Exists() && preview == expected.GetFormattedText() ? 1 : 0, 1);
                Check($"{relic.Id} tooltip agrees with the offer",
                    option.Relic!.DynamicDescription.GetFormattedText() == preview ? 1 : 0, 1);
            }
        }
        var mixedPartner = (ManiMari)manager.EventSynchronizer.GetEventForPlayer(ironclad);
        Check("Mixed partner retains a repeat greeting",
            mixedPartner.DialogueSet.GetValidDialogues(ironclad.Character.Id, 1, 2, true).Count(), 1);
        var longNote = ModelDb.Relic<LongNote>();
        Check("Pippi's new Long Note is allowed with teammates", longNote.IsAllowedAtNeow(pippi) ? 1 : 0, 1);
        Check("Teammates cannot roll the solo-only old Light Long Note", longNote.IsAllowedAtNeow(ironclad) ? 1 : 0, 0);
        await RelicCmd.Obtain<PracticeTicket>(ironclad);
        Check("Mixed Practice Ticket still upgrades a Defend",
            ironclad.Deck.Cards.Count(card => card.Tags.Contains(CardTag.Defend) && card.IsUpgraded), 1);
        var wallet = typeof(PracticeTicket).Assembly.GetType("Pippi.PippiCode.Progression.PpWallet")!;
        Check("Mixed Practice Ticket does not initialize pp for Ironclad",
            (int)AccessTools.Method(wallet, "Balance").Invoke(null, [ironclad])!, 0);
    }

    private static async Task VerifyTwins(Player player, bool light)
    {
        var run = player.RunState;
        var manager = RunManager.Instance;
        var twinGifts = ModelDb.All.OfType<TwinRelic>()
            .Where(relic => relic is not Pippi.PippiCode.Act4.BanchoGift).ToArray();
        Check("Twins registered with twelve gifts", twinGifts.Length, 12);
        Check("Twins rolled in act one", run.Act.Ancient is ManiMari ? 1 : 0, 1);
        if (run.CurrentRoom is not EventRoom { LocalMutableEvent: ManiMari })
            await manager.EnterMapCoord(run.Map.StartingMapPoint.coord);
        var twins = manager.EventSynchronizer.GetLocalEvent() as ManiMari
            ?? throw new InvalidOperationException("The starting room did not enter the twins' event");
        var choice = new Choices();
        using var selector = manager.CardSelectorStack.UseSelector(player, choice);
        var options = twins.CurrentOptions.ToList();
        Check("One option from each pool", options.Count(x => x.Relic is TwinRelic), 3);
        Check("Mani option first", options[0].Relic is MagneticSwitch or FourKey or Rice or Stacking ? 1 : 0, 1);
        Check("Mari option second", options[1].Relic is SevenKey or LongNote or JudgmentLine or PracticeTicket ? 1 : 0, 1);
        Check("Cost option third", options[2].Relic is Chord or MissingKeys or DanTrial or MechanicalKeyboard ? 1 : 0, 1);
        Check("Native room scene loads", twins.CreateBackgroundScene() is not null ? 1 : 0, 1);
        Check("Twin run history loads the color portrait and its outline",
            twins.RunHistoryIcon.ResourcePath.EndsWith("/mani_mari_portrait.png", StringComparison.Ordinal) &&
            twins.RunHistoryIconOutline.ResourcePath.EndsWith("/mani_mari_outline.svg", StringComparison.Ordinal) ? 1 : 0, 1);
        Check("Twin gift icons are packed", twinGifts.Count(relic => ResourceLoader.Exists(relic.PackedIconPath)), 12);
        VerifyTwinMapAppearance(twins);
        VerifyTwinsDialogue(twins, player);
        var (tone, cue) = await VerifyTwinRoomAudio(twins, player);

        var giftId = options[1].Relic!.Id;
        manager.EventSynchronizer.ChooseLocalOption(1);
        await manager.EventSynchronizer.AwaitPendingOptionTasks();
        Check("Choosing a twin gift plays its confirmation", PlayingAsset(cue, "gift_confirm.wav") ? 1 : 0, 1);
        Check("Only the chosen gift is held", player.Relics.OfType<TwinRelic>().Count(), 1);
        Check("Selected gift and completed event", player.Relics.Any(relic => relic.Id == giftId) && twins.IsFinished ? 1 : 0, 1);
        Check("Opening ancient survives a run save",
            RunState.FromSerializable(manager.ToSave(null)).Act.Ancient is ManiMari ? 1 : 0, 1);

        var oldDeck = player.Deck.Cards.ToArray();
        int choicesBefore = choice.Requests;
        choice.Count = 2;
        await RelicCmd.Obtain<FourKey>(player);
        choice.Count = null;
        var newAttacks = player.Deck.Cards.Except(oldDeck).ToArray();
        Check("4k adds selected cards only in Normal", newAttacks.Length, light ? 0 : 2);
        Check("4k upgrades the added Normal attacks", newAttacks.Count(card => card.IsUpgraded && card.Type == CardType.Attack), light ? 0 : 2);
        if (light)
        {
            Check("Light 4k no longer opens a pickup card selector", choice.Requests - choicesBefore, 0);
            Check("Light 4k preserves deck contents", player.Deck.Cards.SequenceEqual(oldDeck) ? 1 : 0, 1);
        }

        var beforeLongNote = player.Deck.Cards.ToArray();
        int goldBefore = player.Gold;
        var longNote = player.GetRelic<LongNote>() ?? await RelicCmd.Obtain<LongNote>(player);
        if (light)
        {
            Check("Light Long Note no longer grants Gold", player.Gold - goldBefore, 0);
            Check("Light Long Note preserves the deck", player.Deck.Cards.SequenceEqual(beforeLongNote) ? 1 : 0, 1);
            Check("Light Long Note no longer grants map jumps", longNote.ShouldAllowFreeTravel() ? 1 : 0, 0);
        }
        else
        {
            var freeSkill = player.Deck.Cards.First(card => card.Type == CardType.Skill &&
                card.Rarity is CardRarity.Uncommon or CardRarity.Rare && card.EnergyCost.GetWithModifiers(CostModifiers.None) == 0);
            var restored = CardModel.FromSerializable(freeSkill.ToSerializable());
            Check("Long Note cost survives serialization", restored.EnergyCost.GetWithModifiers(CostModifiers.None), 0);
            Check("A permanent Long Note card copy stays free after reloading",
                RoundTripDeckCopy(run, freeSkill).EnergyCost.GetWithModifiers(CostModifiers.None), 0);
        }

        int hpBefore = (int)player.Creature.MaxHp;
        int previousUpgrades = player.Deck.Cards.Count(card => card.IsUpgraded);
        CardModel? protectedCard = null;
        if (light)
        {
            var sharp = ModelDb.Enchantment<MegaCrit.Sts2.Core.Models.Enchantments.Sharp>();
            protectedCard = player.Deck.Cards.First(sharp.CanEnchant);
            CardCmd.Enchant<MegaCrit.Sts2.Core.Models.Enchantments.Sharp>(protectedCard, 1);
        }
        await RelicCmd.Obtain<Chord>(player);
        Check("Chord Max HP cost by mode", (int)player.Creature.MaxHp, hpBefore - (light ? 0 : 6));
        var marks = typeof(Chord).Assembly.GetType("Pippi.PippiCode.Ancients.TwinDeckMarks")!;
        var slot = (SavedSpireField<CardModel, int>)AccessTools.Field(marks, "PairSlot").GetValue(null)!;
        int PairSlot(CardModel card) => card.Enchantment is ChordLink link ? link.Amount : slot[card];
        var pair = player.Deck.Cards.Where(card => PairSlot(card) != 0).OrderBy(PairSlot).ToArray();
        Check("Chord marks exactly two distinct deck cards", pair.Length, 2);
        Check("Chord creates one of each pair slot", pair.Select(PairSlot).SequenceEqual([1, 2]) ? 1 : 0, 1);
        if (light)
        {
            Check("Light Chord uses native enchantments", pair.Count(c=>c.Enchantment is ChordLink),2);
            Check("Existing native enchantment isn't overwritten", protectedCard!.Enchantment is MegaCrit.Sts2.Core.Models.Enchantments.Sharp ? 1 : 0,1);
            Check("Light Chord does not upgrade its pair on pickup", player.Deck.Cards.Count(card => card.IsUpgraded), previousUpgrades);
        }
        else
            Check("Normal Chord upgrades both cards", pair.Count(card => card.IsUpgraded), 2);
        foreach (var card in pair)
            Check("Chord pair slot survives serialization", PairSlot(CardModel.FromSerializable(card.ToSerializable())), PairSlot(card));
        Check("A copy does not become one of Chord's paired originals", PairSlot(RoundTripDeckCopy(run, pair[0])), 0);

        if (light)
        {
            await VerifyLightMissingKeys(player);
            var loaded = RunState.FromSerializable(manager.ToSave(null)).Players.Single();
            Check("Light passive twin gifts survive the native run save",
                loaded.Relics.Count(relic => relic is FourKey or LongNote or Chord or MissingKeys), 4);
            Check("Both Chord pair slots survive the native run save",
                loaded.Deck.Cards.Select(PairSlot).Where(value => value != 0).Order().SequenceEqual([1, 2]) ? 1 : 0, 1);
            Check("Both Missing Keys changes survive the native run save",
                loaded.Deck.Cards.Count(IsMissingKeyCard), 2);
            // Simulate an old run that stored its pair only in the custom deck field.
            CardCmd.ClearEnchantment(pair[0]);
            slot[pair[0]] = 1;
            try
            {
                var migrated = RunState.FromSerializable(manager.ToSave(null)).Players.Single();
                Check("Old Light pair migrates into native enchantment", migrated.Deck.Cards.Count(c=>c.Enchantment is ChordLink { Amount:1 }),1);
                Check("Migrated pairing no longer retains obsolete slot field", migrated.Deck.Cards.Count(c=>slot[c] == 1),0);
            }
            finally
            {
                slot[pair[0]] = 0;
                CardCmd.Enchant<ChordLink>(pair[0], 1);
            }
        }

        await VerifyDanTrial(player, light);

        if (player.GetRelic<SevenKey>() is null)
            await RelicCmd.Obtain<SevenKey>(player);
        if (player.GetRelic<JudgmentLine>() is null)
            await RelicCmd.Obtain<JudgmentLine>(player);
        await RelicCmd.Obtain<MagneticSwitch>(player);
        await manager.EnterRoomDebug(RoomType.Monster, MapPointType.Monster, ModelDb.Encounter<BowlbugsWeak>().ToMutable(), false);
        await WaitFor(() => CombatManager.Instance.IsInProgress && player.PlayerCombatState?.Hand.Cards.Count > 0, "First combat");
        Check("Twin ambience stops after leaving the room",
            !GodotObject.IsInstanceValid(tone) || !tone.IsInsideTree() || !tone.Playing ? 1 : 0, 1);
        if (!light)
            await WaitFor(() => player.PlayerCombatState!.Hand.Cards.Any(card => card.BaseReplayCount == 1), "Opening replay");
        Check("7k opening BPM", player.Creature.GetPowerAmount<BpmPower>(), light ? 140 : 210);
        if (light)
            Check("Native deck to combat cloning keeps the two true enchantments",
                player.PlayerCombatState!.AllCards.Count(card => card.DeckVersion is { } original &&
                    pair.Contains(original) && card.Enchantment is ChordLink),2);
        var combat = new CombatCheck(player, choice);
        if (light)
        {
            await WaitFor(() => player.PlayerCombatState is { TurnNumber: 1, Phase: PlayerTurnPhase.Play }, "Light twin opening draw");
            Check("Light 7k increases opening draw but caps it at 7", player.PlayerCombatState!.Hand.Cards.Count, 7);
            await combat.VerifyLightFourKeyAndLongNote();
            await combat.VerifyLightJudgmentLine();
        }
        else
            Check("One opening hand card gains Replay", player.PlayerCombatState!.Hand.Cards.Count(card => card.BaseReplayCount == 1), 1);
        await combat.VerifyChord(pair, light);
    }

    private static bool IsMissingKeyCard(CardModel card) => card is (StrikePippi or DefendPippi) &&
        card.EnergyCost.GetWithModifiers(CostModifiers.None) == 0 && card.Keywords.Contains(CardKeyword.Exhaust);

    private static async Task VerifyLightMissingKeys(Player player)
    {
        var deck = player.Deck.Cards.ToArray();
        int hp = player.Creature.CurrentHp;
        int maxHp = player.Creature.MaxHp;
        await RelicCmd.Obtain<MissingKeys>(player);
        Check("Light Missing Keys neither spends HP nor cuts maximum HP",
            player.Creature.CurrentHp == hp && player.Creature.MaxHp == maxHp ? 1 : 0, 1);
        Check("Light Missing Keys changes neither deck size nor card identities",
            player.Deck.Cards.SequenceEqual(deck) ? 1 : 0, 1);
        var chosen = deck.Where(IsMissingKeyCard).ToArray();
        Check("Missing Keys marks one Strike as 0-cost and Exhaust", chosen.OfType<StrikePippi>().Count(), 1);
        Check("Missing Keys marks one Defend as 0-cost and Exhaust", chosen.OfType<DefendPippi>().Count(), 1);
        foreach (var card in chosen)
        {
            Check("Missing Keys persists on serialized " + card.Id.Entry,
                IsMissingKeyCard(CardModel.FromSerializable(card.ToSerializable())) ? 1 : 0, 1);
            Check("A permanent copy keeps Missing Keys on " + card.Id.Entry,
                IsMissingKeyCard(RoundTripDeckCopy(player.RunState, card)) ? 1 : 0, 1);
        }
    }

    private static bool PlayingAsset(AudioStreamPlayer cue, string file) =>
        cue.Stream?.ResourcePath.EndsWith("/" + file, StringComparison.Ordinal) == true;

    private static void VerifyTwinMapAppearance(ManiMari twins)
    {
        var screen = NMapScreen.Instance ?? throw new InvalidOperationException("The map is missing");
        var point = screen.GetNode<Control>("TheMap/Points").GetChildren().OfType<NAncientMapPoint>().Single();
        var icon = point.GetNode<TextureRect>("Icon");
        var outline = icon.GetNode<TextureRect>("Outline");
        Check("Twin map node loads the dedicated ink drawing and outline",
            icon.Texture.ResourcePath.EndsWith("/mani_mari_map.png", StringComparison.Ordinal) &&
            outline.Texture.ResourcePath.EndsWith("/mani_mari_map_outline.png", StringComparison.Ordinal) ? 1 : 0, 1);
        Check("Twin ink drawing is loaded at the native ancient map size", twins.MapIcon.GetWidth(), 200);
        Check("Twin map outline matches the ink drawing size", twins.MapIconOutline.GetWidth(), 200);
        var previous = point.State;
        try
        {
            point.State = MapPointState.Traveled;
            point.RefreshVisualsInstantly();
            Check("Visited twins use the native map ink", icon.SelfModulate == StsColors.pathDotTraveled ? 1 : 0, 1);

            point.State = MapPointState.Travelable;
            Check("Available twins use the native map ink", icon.SelfModulate == StsColors.pathDotTraveled ? 1 : 0, 1);

            point.State = MapPointState.Untravelable;
            Check("Unavailable twins use the native map tint", icon.SelfModulate == StsColors.bossNodeUntraveled ? 1 : 0, 1);
        }
        finally
        {
            point.State = previous;
            point.RefreshVisualsInstantly();
        }

        var marker = screen.GetNode<NMapMarker>("TheMap/MapMarker");
        Check("Native map marker loads Pippi's portrait",
            marker.Texture?.ResourcePath.EndsWith("/character_icon_char_name.png", StringComparison.Ordinal) == true ? 1 : 0, 1);
    }

    private static void VerifyTwinsDialogue(ManiMari twins, Player player)
    {
        var dialogues = twins.DialogueSet.CharacterDialogues[player.Character.Id.Entry];
        Check("Twin visit lengths are one, three, and two lines",
            dialogues.Select(d => d.Lines.Count).SequenceEqual([1, 3, 2]) ? 1 : 0, 1);
        Check("Second visit alternates Mari, pippi, and Mani",
            dialogues[1].Lines.Select(line => line.Speaker).SequenceEqual([
                AncientDialogueSpeaker.Ancient, AncientDialogueSpeaker.Character, AncientDialogueSpeaker.Ancient
            ]) ? 1 : 0, 1);
        Check("Later visits put pippi after the twins", dialogues[2].Lines is
            [{ Speaker: AncientDialogueSpeaker.Ancient }, { Speaker: AncientDialogueSpeaker.Character }] ? 1 : 0, 1);
        foreach (int previousVisits in new[] { 1, 2, 5 })
        {
            var eligible = twins.DialogueSet.GetValidDialogues(player.Character.Id, previousVisits, previousVisits,
                allowAnyCharacterDialogues: true).ToArray();
            Check("Native twin dialogue for " + previousVisits + " previous visits",
                eligible.Length == 1 && eligible[0] == dialogues[Math.Min(2, previousVisits)] ? 1 : 0, 1);
        }

        var historyType = typeof(ManiMari).Assembly.GetType("Pippi.PippiCode.Character.PippiGreetingHistory")!;
        var recordVisit = AccessTools.Method(historyType, "RecordVisit");
        int Visit(ConfigFile history, string encounter, int completed = 0) => (int)recordVisit.Invoke(null,
            [history, twins.Id.Entry, encounter, 2, completed, false])!;
        using var history = new ConfigFile();
        Check("First twin encounter selects visit zero", Visit(history, "first"), 0);
        Check("Second twin encounter selects visit one", Visit(history, "second"), 1);
        Check("Third twin encounter selects visit two", Visit(history, "third"), 2);
        Check("Later twin encounters stay on visit two", Visit(history, "later"), 2);
        using var reloaded = new ConfigFile();
        Check("Twin encounter history reloads", (int)reloaded.Parse(history.EncodeToText()), (int)Error.Ok);
        Check("Reopening the second twin encounter keeps its dialogue", Visit(reloaded, "second"), 1);
        using var existingProfile = new ConfigFile();
        Check("Existing profile visits seed the twin sequence", Visit(existingProfile, "upgrade", completed: 1), 1);
    }

    private static async Task<(AudioStreamPlayer Tone, AudioStreamPlayer Cue)> VerifyTwinRoomAudio(ManiMari twins, Player player)
    {
        var root = ((SceneTree)Engine.GetMainLoop()).Root;
        await WaitFor(() => root.FindChild("TwinRoomTone", recursive: true, owned: false) is AudioStreamPlayer { Playing: true },
            "Twin room ambience starts");
        var tone = (AudioStreamPlayer)root.FindChild("TwinRoomTone", recursive: true, owned: false);
        var cue = (AudioStreamPlayer)root.FindChild("TwinRoomCue", recursive: true, owned: false);
        Check("Twin ambience loops on the game SFX bus",
            tone.Stream is AudioStreamWav { LoopMode: AudioStreamWav.LoopModeEnum.Forward, LoopEnd: > 0 } &&
            tone.Bus != new StringName("Master") && tone.Bus == cue.Bus ? 1 : 0, 1);
        await WaitFor(() => PlayingAsset(cue, "mani_reply.wav"), "Native first-visit dialogue plays Mani's reply");
        Check("Native first-visit dialogue plays Mani's reply", 1, 1);

        var dialogues = twins.DialogueSet.CharacterDialogues[player.Character.Id.Entry];
        foreach (var (line, file) in new[]
        {
            (dialogues[1].Lines[0], "mari_reply.wav"),
            (dialogues[1].Lines[2], "mani_reply.wav"),
            (dialogues[2].Lines[0], "twins_reply.wav"),
        })
        {
            var speaker = NAncientDialogueLine.Create(line, twins, player.Character);
            try
            {
                speaker.PlaySfx();
                Check("Native twin dialogue plays " + file, PlayingAsset(cue, file) ? 1 : 0, 1);
            }
            finally
            {
                speaker.Free();
            }
        }
        return (tone, cue);
    }

    private static async Task VerifyDanTrial(Player player, bool light)
    {
        int before = (int)player.Creature.CurrentHp;
        var trial = await RelicCmd.Obtain<DanTrial>(player);
        Check("Dan Trial pickup HP cost by mode", (int)player.Creature.CurrentHp, before - (light ? 0 : 10));
        if (light)
        {
            Check("Light Dan Trial has not consumed a rematch on pickup", trial.IsUsedUp ? 1 : 0, 0);
            return; // The Light-specific rematch and its rewards have a separate combat probe.
        }
        var run = player.RunState;
        for (int i = 0; i < 2; i++)
        {
            var room = new CombatRoom(run.Act.AllEliteEncounters.First().ToMutable(), run);
            var rewards = new RewardsSet(player).WithRewardsFromRoom(room);
            var defaultCardRewards = rewards.Rewards.OfType<CardReward>().ToArray();
            await rewards.GenerateWithoutOffering();
            Check("Normal Dan Trial gives a rare relic at each elite", rewards.Rewards.OfType<RelicReward>()
                .Count(reward => reward.Rarity == RelicRarity.Rare && reward.Relic?.Rarity == RelicRarity.Rare), 1);
            Check("Normal Dan Trial does not add a bonus card reward",
                rewards.Rewards.OfType<CardReward>().Except(defaultCardRewards).Count(), 0);
        }
    }

    private sealed partial class CombatCheck
    {
        internal async Task VerifyLightFourKeyAndLongNote()
        {
            if (Owner.HasPower<SlothPower>()) await PowerCmd.Remove<SlothPower>(Owner);
            await EmptyHand();
            var fourth = await Add<DefendIronclad>();
            Check("4k does not discount the next card at turn start",
                fourth.EnergyCost.GetWithModifiers(CostModifiers.All), 1);
            await Play<DefendIronclad>();
            await Play<DefendIronclad>();
            Check("4k does not discount the third card", fourth.EnergyCost.GetWithModifiers(CostModifiers.All), 1);
            await Play<DefendIronclad>();
            Check("4k discounts the fourth card by 1", fourth.EnergyCost.GetWithModifiers(CostModifiers.All), 0);
            int energy = State.Energy;
            if (!fourth.TryManualPlay(null))
                throw new InvalidOperationException("Could not enqueue the discounted fourth card");
            await WaitFor(() => fourth.Pile?.Type == PileType.Discard && Plays(fourth) == 1, "Light 4k card resolution");
            Check("Playing the fourth card pays the discounted cost", State.Energy, energy);

            var left = await Add<DefendIronclad>();
            var right = await Add<DefendIronclad>();
            Check("The fifth card pays the regular cost", right.EnergyCost.GetWithModifiers(CostModifiers.All), 1);
            // Prevent a reshuffle from accidentally drawing the card discarded on the left.
            while (State.DrawPile.Cards.Count < 7)
                await Add<DefendIronclad>(PileType.Draw);

            PlayerCmd.EndTurn(player, canBackOut: false);
            await WaitFor(() => State is { TurnNumber: 2, Phase: PlayerTurnPhase.Play }, "Light Long Note next turn");
            Check("Long Note retains the actual card on the right", State.Hand.Cards.Contains(right) ? 1 : 0, 1);
            Check("Long Note does not retain the card on the left", State.Hand.Cards.Contains(left) ? 1 : 0, 0);
            Check("Long Note discounts the retained card next turn", right.EnergyCost.GetWithModifiers(CostModifiers.Local), 0);
            Check("Long Note does not change the permanent cost", right.EnergyCost.GetWithModifiers(CostModifiers.None), 1);
            await EmptyHand();
            var next = await Add<DefendIronclad>();
            Check("4k's discount is not active at the start of the next turn", next.EnergyCost.GetWithModifiers(CostModifiers.All), 1);
            await Play<DefendIronclad>();
            await Play<DefendIronclad>();
            await Play<DefendIronclad>();
            Check("4k resets and discounts the next turn's fourth card too", next.EnergyCost.GetWithModifiers(CostModifiers.All), 0);
        }

        internal async Task VerifyLightJudgmentLine()
        {
            var enemy = Enemy;
            await CreatureCmd.LoseBlock(_context, enemy, enemy.Block, null);
            int before = enemy.CurrentHp;
            await CreatureCmd.LoseBlock(_context, Owner, Owner.Block, null);
            await CreatureCmd.GainBlock(Owner, 3, ValueProp.Unpowered, null);
            await DamageCmd.Attack(3).FromMonster(enemy.Monster!)
                .WithHitCount(2).WithNoAttackerAnim().Execute(_context);
            Check("Judgment Line skips a partially blocked attack", enemy.CurrentHp, before);
            await CreatureCmd.GainBlock(Owner, 20, ValueProp.Unpowered, null);
            await DamageCmd.Attack(3).FromMonster(enemy.Monster!)
                .WithHitCount(2).WithNoAttackerAnim().Execute(_context);
            Check("Judgment Line reflects the damage of both fully blocked hits", before - enemy.CurrentHp, 6);
        }

        internal async Task VerifyChord(CardModel[] pair, bool light)
        {
            var relic = player.GetRelic<Chord>()!;
            var first = State.AllCards.Single(card => card.DeckVersion == pair[0]);
            var second = State.AllCards.Single(card => card.DeckVersion == pair[1]);
            await EmptyHand();
            await relic.BeforeCombatStart();
            int handLimit = light ? 7 : CardPile.MaxCardsInHand;
            var fillers = State.AllCards.Where(card => card != first && card != second)
                .Take(handLimit - 1).ToArray();
            await CardPileCmd.Add(fillers, PileType.Hand);

            await CardPileCmd.Add([first, second], PileType.Discard);
            await CardPileCmd.Add(second, PileType.Draw, CardPilePosition.Top);
            await CardPileCmd.Add(first, PileType.Draw, CardPilePosition.Top);
            await CardPileCmd.Draw(_context, 1, player);
            Check("Chord leaves the partner in the draw pile when the hand is full", second.Pile?.Type == PileType.Draw ? 1 : 0, 1);

            await EmptyHand();
            await CardPileCmd.Add(first, PileType.Draw, CardPilePosition.Top);
            int previousCost = second.EnergyCost.GetWithModifiers(CostModifiers.Local);
            int Draws(CardModel card) => CombatManager.Instance.History.Entries.OfType<CardDrawnEntry>().Count(e => e.Card == card);
            int secondDraws = Draws(second);
            await CardPileCmd.Draw(_context, 1, player);
            Check("Chord retries after a full hand and moves the pair", State.Hand.Cards.Contains(second) ? 1 : 0, 1);
            if (!light)
            {
                Check("Normal Chord makes the moved card free this turn", second.EnergyCost.GetWithModifiers(CostModifiers.Local), 0);
                return;
            }

            Check("Light Chord does not discount the partner", second.EnergyCost.GetWithModifiers(CostModifiers.Local), previousCost);
            Check("Light Chord records the partner's actual draw", Draws(second) - secondDraws, 1);
            await EmptyHand();
            await CardPileCmd.Add(first, PileType.Draw, CardPilePosition.Top);
            await CardPileCmd.Add(second, PileType.Draw, CardPilePosition.Top);
            int firstDraws = Draws(first);
            await CardPileCmd.Draw(_context, 1, player);
            Check("Light Chord works in either direction, again the same turn",
                State.Hand.Cards.Contains(first) && State.Hand.Cards.Contains(second) && Draws(first) == firstDraws + 1 ? 1 : 0, 1);
            await EmptyHand();
            // The partner must be in the draw pile, not just somewhere outside the hand.
            await CardPileCmd.Add(first, PileType.Draw, CardPilePosition.Top);
            await CardPileCmd.Draw(_context, 1, player);
            Check("Light Chord does not recover a discarded partner", second.Pile?.Type == PileType.Discard ? 1 : 0, 1);
        }
    }
}
