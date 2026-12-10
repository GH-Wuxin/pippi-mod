using BaseLib.Utils;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Ancients;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Map;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Acts;
using MegaCrit.Sts2.Core.Models.Characters;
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
using Stream = Pippi.PippiCode.Cards.Stream;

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
            foreach (var (relic, word) in new (RelicModel, string)[]
            {
                (ModelDb.Relic<MagneticSwitch>(), "Combo"), (ModelDb.Relic<Stacking>(), "Combo"),
                (ModelDb.Relic<JudgmentLine>(), "BPM"), (ModelDb.Relic<PracticeTicket>(), "pp")
            })
            {
                var option = (MegaCrit.Sts2.Core.Events.EventOption)offer.Invoke(e, [relic.ToMutable(), null, "INITIAL"])!;
                string preview = option.Description.GetFormattedText();
                Check($"{relic.Id} preview for {player.Character.Id}", preview.Contains(word) == usesRhythm ? 1 : 0, 1);
                Check($"{relic.Id} tooltip agrees with the offer",
                    option.Relic!.DynamicDescription.GetFormattedText() == preview ? 1 : 0, 1);
            }
        }
        var mixedPartner = (ManiMari)manager.EventSynchronizer.GetEventForPlayer(ironclad);
        Check("Mixed partner retains a repeat greeting",
            mixedPartner.DialogueSet.GetValidDialogues(ironclad.Character.Id, 1, 2, true).Count(), 1);
        Check("Light Long Note follows the solo-only Winged Boots rule", ModelDb.Relic<LongNote>().IsAllowed(run) ? 1 : 0, 0);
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
        choice.Count = light ? 1 : 2;
        await RelicCmd.Obtain<FourKey>(player);
        choice.Count = null;
        var newAttacks = player.Deck.Cards.Except(oldDeck).ToArray();
        Check("4k adds selected cards to the deck", newAttacks.Length, light ? 1 : 2);
        Check("4k upgrades the added attacks", newAttacks.Count(card => card.IsUpgraded && card.Type == CardType.Attack), light ? 1 : 2);
        if (light)
        {
            var restored = CardModel.FromSerializable(newAttacks[0].ToSerializable());
            Check("4k innate survives serialization", restored.Keywords.Contains(CardKeyword.Innate) ? 1 : 0, 1);
            Check("A permanent 4k card copy retains Innate after reloading",
                RoundTripDeckCopy(run, newAttacks[0]).Keywords.Contains(CardKeyword.Innate) ? 1 : 0, 1);
        }
        else
        {
            if (player.GetRelic<LongNote>() is null)
                await RelicCmd.Obtain<LongNote>(player);
            var freeSkill = player.Deck.Cards.First(card => card.Type == CardType.Skill &&
                card.Rarity is CardRarity.Uncommon or CardRarity.Rare && card.EnergyCost.GetWithModifiers(CostModifiers.None) == 0);
            var restored = CardModel.FromSerializable(freeSkill.ToSerializable());
            Check("Long Note cost survives serialization", restored.EnergyCost.GetWithModifiers(CostModifiers.None), 0);
            Check("A permanent Long Note card copy stays free after reloading",
                RoundTripDeckCopy(run, freeSkill).EnergyCost.GetWithModifiers(CostModifiers.None), 0);
        }

        int hpBefore = (int)player.Creature.MaxHp;
        await RelicCmd.Obtain<Chord>(player);
        Check("Chord costs 6 maximum HP", (int)player.Creature.MaxHp, hpBefore - 6);
        var marks = typeof(Chord).Assembly.GetType("Pippi.PippiCode.Ancients.TwinDeckMarks")!;
        var slot = (SavedSpireField<CardModel, int>)AccessTools.Field(marks, "PairSlot").GetValue(null)!;
        var pair = player.Deck.Cards.Where(card => slot[card] != 0).ToArray();
        Check("Chord marks and upgrades two cards", pair.Count(card => card.IsUpgraded), 2);
        foreach (var card in pair)
            Check("Chord pair slot survives serialization", slot[CardModel.FromSerializable(card.ToSerializable())], slot[card]);
        Check("A copy does not become one of Chord's paired originals", slot[RoundTripDeckCopy(run, pair[0])], 0);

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
        Check("7k opening BPM", player.Creature.GetPowerAmount<BpmPower>(), light ? 165 : 210);
        var combat = new CombatCheck(player, choice);
        if (light)
        {
            await combat.VerifyMagneticSwitch();
            await combat.VerifyJudgmentLine();
        }
        else
            Check("One opening hand card gains Replay", player.PlayerCombatState!.Hand.Cards.Count(card => card.BaseReplayCount == 1), 1);
        await combat.VerifyChord(pair, light);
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
        await RelicCmd.Obtain<DanTrial>(player);
        Check("Dan Trial costs 10 HP", (int)player.Creature.CurrentHp, before - 10);
        var run = player.RunState;
        for (int i = 0; i < 2; i++)
        {
            var room = new CombatRoom(run.Act.AllEliteEncounters.First().ToMutable(), run);
            var rewards = new RewardsSet(player).WithRewardsFromRoom(room);
            var defaultCardRewards = rewards.Rewards.OfType<CardReward>().ToArray();
            await rewards.GenerateWithoutOffering();
            Check("Dan Trial adds the selected rare reward", rewards.Rewards.OfType<RelicReward>()
                .Count(reward => reward.Rarity == RelicRarity.Rare && reward.Relic?.Rarity == RelicRarity.Rare),
                light && i == 1 ? 0 : 1);
            var bonusCardRewards = rewards.Rewards.OfType<CardReward>().Except(defaultCardRewards).ToArray();
            Check("Dan Trial adds a card reward only after the first Light Elite victory", bonusCardRewards.Length,
                light && i == 0 ? 1 : 0);
            if (light && i == 0)
            {
                var cards = bonusCardRewards.SelectMany(reward => reward.Cards).ToArray();
                Check("Dan Trial offers three card choices", cards.Length, 3);
                Check("Dan Trial's card choices are rare and distinct", cards
                    .Where(card => card.Rarity == CardRarity.Rare).DistinctBy(card => card.Id).Count(), 3);
            }
        }
    }

    private sealed partial class CombatCheck
    {
        private static List<decimal>? _magneticHitBonuses;

        private static void RecordMagneticHit(CardModel? cardSource, CardPlay? cardPlay, decimal __result)
        {
            if (cardSource is Stream && cardPlay is not null)
                _magneticHitBonuses?.Add(__result);
        }

        internal async Task VerifyMagneticSwitch()
        {
            await CreatureCmd.GainMaxHp(Enemy, 1000);
            await EmptyHand();
            var hook = AccessTools.DeclaredMethod(typeof(MagneticSwitch), nameof(MagneticSwitch.ModifyDamageAdditive));
            var track = new Harmony("ReplayCheck.MagneticSwitch");
            track.Patch(hook, postfix: new HarmonyMethod(typeof(CombatCheck), nameof(RecordMagneticHit)));
            try
            {
                _magneticHitBonuses = [];
                int before = ComboAmount;
                var first = await Play<Stream>();
                int firstCombo = ComboAmount - before;
                int hits = first.DynamicVars["Hits"].IntValue;
                Check("Magnetic Switch sees every hit of Stream", _magneticHitBonuses.Count, hits);
                Check("Magnetic Switch adds 2 to each hit", _magneticHitBonuses.Count(value => value == 2), hits);
                _magneticHitBonuses.Clear();
                before = ComboAmount;
                await Play<Stream>();
                Check("Magnetic Switch grants 20 Combo on top of the card", firstCombo - (ComboAmount - before), 20);
                Check("Second Attack gets no Magnetic Switch damage", _magneticHitBonuses.Count(value => value != 0), 0);
            }
            finally
            {
                _magneticHitBonuses = null;
                track.Unpatch(hook, HarmonyPatchType.Postfix, track.Id);
            }
        }

        internal async Task VerifyJudgmentLine()
        {
            var line = player.GetRelic<JudgmentLine>()!;
            var enemy = Enemy;
            await CreatureCmd.LoseBlock(_context, Owner, Owner.Block, null);
            await CreatureCmd.GainBlock(Owner, 3, ValueProp.Unpowered, null);
            await DamageCmd.Attack(3).FromMonster(enemy.Monster!)
                .WithHitCount(2).WithNoAttackerAnim().Execute(_context);
            Check("Judgment Line skips a partially blocked attack", (int)line.ModifyHandDraw(player, 5), 5);
            await CreatureCmd.GainBlock(Owner, 20, ValueProp.Unpowered, null);
            await DamageCmd.Attack(3).FromMonster(enemy.Monster!)
                .WithHitCount(2).WithNoAttackerAnim().Execute(_context);
            Check("Judgment Line counts a fully blocked multi-hit attack", (int)line.ModifyHandDraw(player, 5), 6);
        }

        internal async Task VerifyChord(CardModel[] pair, bool light)
        {
            var relic = player.GetRelic<Chord>()!;
            var first = State.AllCards.Single(card => card.DeckVersion == pair[0]);
            var second = State.AllCards.Single(card => card.DeckVersion == pair[1]);
            await EmptyHand();
            await relic.BeforeCombatStart();
            var fillers = State.AllCards.Where(card => card != first && card != second)
                .Take(CardPile.MaxCardsInHand - 1).ToArray();
            await CardPileCmd.Add(fillers, PileType.Hand);

            await CardPileCmd.Add([first, second], PileType.Discard);
            await CardPileCmd.Add(second, PileType.Draw, CardPilePosition.Top);
            await CardPileCmd.Add(first, PileType.Draw, CardPilePosition.Top);
            await CardPileCmd.Draw(_context, 1, player);
            Check("Chord leaves the partner in the draw pile when the hand is full", second.Pile?.Type == PileType.Draw ? 1 : 0, 1);

            await EmptyHand();
            await CardPileCmd.Add(first, PileType.Draw, CardPilePosition.Top);
            await CardPileCmd.Draw(_context, 1, player);
            Check("Chord retries after a full hand and moves the pair", State.Hand.Cards.Contains(second) ? 1 : 0, 1);
            if (!light)
                Check("Chord makes the moved card free this turn", second.EnergyCost.GetWithModifiers(CostModifiers.Local), 0);
        }
    }
}
