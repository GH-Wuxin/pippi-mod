using Godot;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Map;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Acts;
using MegaCrit.Sts2.Core.Models.Cards;
using MegaCrit.Sts2.Core.Models.Encounters;
using MegaCrit.Sts2.Core.Models.Events;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Models.Relics;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Nodes.Cards;
using MegaCrit.Sts2.Core.Nodes.Events;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Nodes.Vfx;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Saves;
using MegaCrit.Sts2.Core.Unlocks;
using MegaCrit.Sts2.Core.ValueProps;
using MegaCrit.Sts2.Core.Nodes.Screens.Map;
using MegaCrit.Sts2.Core.Nodes.Screens;
using MegaCrit.Sts2.Core.Nodes.Screens.Capstones;
using MegaCrit.Sts2.Core.Nodes.Screens.Overlays;
using MegaCrit.Sts2.Core.Nodes.GodotExtensions;
using Pippi.PippiCode.Act4;
using Pippi.PippiCode.Powers;
using Environment = System.Environment;
using PippiCharacter = Pippi.PippiCode.Character.Pippi;

public static partial class ReplayCheck
{
    private static async Task VerifyFourthAct(NGame game, bool light)
    {
        string job = Environment.GetEnvironmentVariable("PIPPI_REPLAY_SUITE") ?? "";
        bool wc = job.Contains("-whitecar-");
        bool revised = light && !wc;
        var player = Player.CreateForNewRun<PippiCharacter>(UnlockState.all, 1);
        MegaCrit.Sts2.Core.Saves.SaveManager.Instance.Progress.MarkFtueAsComplete("rest_site_ftue");
        if (Environment.GetEnvironmentVariable("PIPPI_ACT4_FRAME_DIR") is { Length: > 0 })
            Engine.TimeScale = 1.8;
        await game.StartNewSingleplayerRun(player, true,
            [ModelDb.Act<Overgrowth>(), ModelDb.Act<Hive>(), ModelDb.Act<Glory>()], [],
            "PPY4CHECK", light ? GameMode.Dread : GameMode.Standard, false, 10, null);
        var manager = RunManager.Instance;
        var run = player.RunState;
        if (wc) SetChallenges((RunState)run, 64);
        bool checkRecords = revised && job.Contains("-alternate-");
        void RecordPeaks(int bpm, int combo) => HarmonyLib.AccessTools.Method(typeof(BanchoStats), "Record")
            .Invoke(null, [player, bpm, combo]);
        if (checkRecords)
        {
            RecordPeaks(495, 105);
            RecordPeaks(211, 816);
        }
        bool hadDoubleBoss = run.Acts[2].HasSecondBoss;
        Check("Native third act keeps Double Boss before the transition", hadDoubleBoss ? 1 : 0, 1);
        bool warm = DisplayServer.GetName() != "headless" &&
            Environment.GetEnvironmentVariable("PIPPI_REPLAY_SUITE")!.Contains("-warm-");
        if (warm)
            run.Acts[2].SetSecondBossEncounter(ModelDb.Encounter<Pippi.PippiCode.Monsters.TaikoFinalFight>());
        await manager.EnterAct(2, doTransition: false);
        await manager.EnterNextAct();
        Check("Third-act exit opens ppy’s escape", run.CurrentRoom is EventRoom { CanonicalEvent: PpyBeforeFourthAct } ? 1 : 0, 1);
        await WaitFor(() => NEventRoom.Instance?.Layout is NCombatEventLayout { EmbeddedCombatRoom: not null }, "Architect dialogue layout");
        Check("The two actors share the native Architect scene",
            NCombatRoom.Instance!.CreatureNodes.Any(n => n.Entity.Player == player) &&
            NCombatRoom.Instance.CreatureNodes.Any(n => n.Entity.Monster is Ppy) ? 1 : 0, 1);
        string[] lines = Enumerable.Range(0, 6).Select(i =>
            new MegaCrit.Sts2.Core.Localization.LocString("events", "PIPPI-PPY_BEFORE_FOURTH_ACT.dialogue." + i).GetFormattedText()).ToArray();
        for (int line = 0; line < lines.Length; line++)
        {
            string expectedLine = lines[line];
            await WaitFor(() => ContainsBubble((SceneTree)Engine.GetMainLoop(), expectedLine), "native line " + line);
            Check("Native speech bubble shows line " + (line + 1), 1, 1);
            if (line is 0 or 1)
                await CaptureFourthFrame($"01-{line}-summit-talk", delay: 0.80);
            if (line == lines.Length - 1)
                await CaptureFourthFrame("01-final-pivot", "pivot");
            if (line == lines.Length - 1) break;
            await WaitFor(FourthOptionVisible, "dialogue option visible");
            await ChooseFourth(0);
        }
        await WaitFor(() => run.CurrentActIndex == 3 && run.Act is PippiFourthAct && run.CurrentRoom is MapRoom,
            "enter fourth-act map");

        if (warm)
        {
            await WaitFor(() => NRun.Instance?.GetNodeOrNull<Node>("PippiWarmup") is { } v &&
                v.Call("finished").AsBool(), "native Pippi visual preload");
            var retained = NRun.Instance!.GetNode<Node>("PippiWarmup").Get("retained").AsGodotDictionary();
            foreach (var path in new[] { "vfx/command_delete", "vfx/purge", "vfx/song_delete", "monsters/taiko_works/drum_loft", "act4/recital_bg_0" })
                Check("Preloaded " + path, retained.ContainsKey("res://Pippi/scenes/" + path + ".tscn") ? 1 : 0, 1);
        }
        Check("Fourth act adds a single act and a single boss", run.Acts.Count == 4 && !run.Act.HasSecondBoss ? 1 : 0, 1);
        Check("Third-act boss pairing survives late insertion", run.Acts[2].HasSecondBoss == hadDoubleBoss ? 1 : 0, 1);
        var points = new List<MapPoint> { run.Map.StartingMapPoint };
        while (points[^1].Children.Count > 0)
            points.Add(points[^1].Children.Single());
        MapPointType[] expected = [MapPointType.Ancient, MapPointType.RestSite, MapPointType.Unknown,
            MapPointType.Shop, MapPointType.RestSite, MapPointType.Boss];
        Check("Fixed fourth-act path", points.Select(point => point.PointType).SequenceEqual(expected) ? 1 : 0, 1);
        await CaptureFourthFrame("02-map", delay: 2.6);

        var choices = new Choices { Count = 99 };
        using var chooser = manager.CardSelectorStack.UseSelector(player, choices);
        await manager.EnterMapCoord(points[0].coord);
        await WaitFor(() => manager.EventSynchronizer.GetLocalEvent() is BanchoBot, "Bancho event initialized");
        var bancho = manager.EventSynchronizer.GetLocalEvent();
        Check("Bancho shows one gift from each of three pools", bancho.CurrentOptions.Count, 3);
        var gifts = ModelDb.All.OfType<BanchoGift>().ToArray();
        var statuses = ModelDb.All.OfType<PpyPhasePower>().ToArray();
        Check("Bancho catalogue including !mp ban", gifts.Length, 10);
        Check("Every Bancho gift has distinct art", gifts.Select(r => r.PackedIconPath).Distinct().Count(), gifts.Length);
        Check("Eleven distinct ppy status sprites", statuses.Select(p => p.CustomPackedIconPath).Distinct().Count(), 11);
        foreach (var gift in gifts)
        {
            Check(gift.Id.Entry + " small art", gift.Icon.GetWidth(), 94);
            Check(gift.Id.Entry + " matching outline", gift.IconOutline.GetWidth(), 94);
            Check(gift.Id.Entry + " large art", gift.BigIcon.GetWidth(), 256);
        }
        foreach (var status in statuses)
        {
            Check(status.Id.Entry + " small art", status.Icon.GetWidth(), 64);
            Check(status.Id.Entry + " large art", status.BigIcon.GetWidth(), 256);
        }
        Check("HR pedal keeps separate art from the standalone mod badge",
            ModelDb.Relic<BanchoHr>().Icon.GetRid() != ModelDb.Power<HardRockPower>().Icon.GetRid() ? 1 : 0, 1);
        Check("DT watch keeps its case even with a personal skin",
            ModelDb.Relic<BanchoDt>().Icon.GetRid() != ModelDb.Power<DoubleTimeChallengePower>().Icon.GetRid() ? 1 : 0, 1);
        Check("Bancho’s screen is visible", NEventRoom.Instance?.FindChild("Terminal", true, false) != null ? 1 : 0, 1);
        await CaptureFourthFrame("03-bancho", delay: 2.7);
        await ChooseFourth(0);
        Check("Bancho grants one of his gifts", player.Relics.OfType<BanchoGift>().Count(), 1);
        // These gifts intentionally change the damage and artifact amounts exercised below.
        if (player.GetRelic<BanchoHr>() is { } hr)
            await RelicCmd.Remove(hr);
        if (player.GetRelic<BanchoKick>() is { } kick)
            await RelicCmd.Remove(kick);

        // Enter the actual map nodes before exercising both reward paths.
        await manager.EnterMapCoord(points[1].coord);
        bool hasMember = job.Contains("-member-"), hasCourier = hasMember || job.Contains("-courier-");
        if (hasCourier) await RelicCmd.Obtain<TheCourier>(player);
        if (hasMember) await RelicCmd.Obtain<MembershipCard>(player);
        await manager.EnterMapCoord(points[2].coord);
        Check("Unknown node always opens Settings", run.CurrentRoom is EventRoom { CanonicalEvent: Act4Settings } ? 1 : 0, 1);
        var settings = manager.EventSynchronizer.GetLocalEvent();
        await CaptureFourthFrame("04-settings", delay: 1.06);
        int oldGold = player.Gold;
        int oldCards = player.Deck.Cards.Count;
        Check("Large mapping description matches mode",settings.CurrentOptions[0].Description.GetFormattedText().Contains(light?"400":"1000")?1:0,1);
        Check("Small mapping description matches mode",settings.CurrentOptions[1].Description.GetFormattedText().Contains(light?"2":"4")?1:0,1);
        bool alternate = job.Contains("-alternate-");
        bool large = light != alternate;
        if (large)
        {
            RelicModel gift = hasMember ? ModelDb.Relic<OldCoin>() : hasCourier ? ModelDb.Relic<MembershipCard>() : ModelDb.Relic<TheCourier>();
            if (light) Check("Mapping shows actual gift", settings.CurrentOptions[0].Description.GetFormattedText().Contains(gift.Title.GetFormattedText()) ? 1 : 0, 1);
            await ChooseFourth(0);
            if (!hasMember) Check("Large mapping grants gold by mode", player.Gold, oldGold + (light ? 400 : 1000));
            Check("Large mapping grants " + gift.Id.Entry, player.Relics.Count(r => r.Id == gift.Id), 1);
            if (hasCourier) return;
        }
        else
        {
            await ChooseFourth(1);
            int remaining = oldCards - (light ? 2 : 4);
            Check("Small mapping removes cards before asking to copy", player.Deck.Cards.Count, remaining);
            Check("Copying is the next page in the same event", settings.CurrentOptions.Count, 2);
            await ChooseFourth(0);
            Check("Copying duplicates the remaining deck", player.Deck.Cards.Count, remaining * 2);
        }
        int relicCount = player.Relics.Count;
        var selecting = ChooseFourth(light && !alternate ? 0 : 1);
        if (light)
        {
            await WaitFor(() => NOverlayStack.Instance?.Peek() is NChooseARelicSelection, "three volume gifts");
            var screen = (NChooseARelicSelection)NOverlayStack.Instance!.Peek()!;
            var row = screen.GetNode<Control>("RelicRow");
            Check("Volume shows 3 choices", row.GetChildCount(), 3);
            screen.Call("SelectHolder", row.GetChild(0));
        }
        await selecting;
        Check("Volume grants one Ancient relic", player.Relics.Count, relicCount + 1);
        int previousCards = player.Deck.Cards.Count;
        int previousRelics = player.Relics.Count;
        string dimCards=settings.CurrentOptions[0].Description.GetFormattedText();
        Check("Dim card description matches both limits",dimCards.Contains(light?"25":"30")&&(light || dimCards.Contains("5"))?1:0,1);
        Check("Dim relic description matches mode",settings.CurrentOptions[1].Description.GetFormattedText().Contains(light?"2":"4")?1:0,1);
        await ChooseFourth(large ? 1 : 0);
        if (large)
            {
            Check("Dim 0 percent grants four relics", player.Relics.Count, previousRelics + 4);
            Check("Dim 0 guaranteed rares", player.Relics.Skip(previousRelics).Count(r => r.Rarity == RelicRarity.Rare) >= (light ? 2 : 4) ? 1 : 0, 1);
        }
        else
        {
            Check("Dim 100 offer count", choices.LastPool, light ? 25 : 30);
            Check("Dim 100 selection limit", choices.LastLimit, light ? 25 : 5);
            if (light)
                Check("Dim 100 excludes starter, ancient and power cards", player.Deck.Cards.Skip(previousCards)
                    .Count(c => c.Type is CardType.Attack or CardType.Skill && c.Rarity is CardRarity.Common or CardRarity.Uncommon or CardRarity.Rare), 25);
            Check("Dim 100 grants all chosen cards", player.Deck.Cards.Count, previousCards + (light ? 25 : 5));
        }
        var wallet = typeof(Ppy).Assembly.GetType("Pippi.PippiCode.Progression.PpWallet")!;
        wallet.GetMethod("Refund")!.Invoke(null, [player, 879]);
        Check("Light has skip", settings.CurrentOptions.Count, light ? 3 : 2);
        int balance = (int)wallet.GetMethod("Balance")!.Invoke(null, [player])!;
        bool skip = light && alternate;
        await ChooseFourth(skip ? 2 : 0);
        Check("Chart pp after choice", (int)wallet.GetMethod("Balance")!.Invoke(null, [player])!, skip ? balance : 0);
        Check("Settings is finished after its four groups", settings.IsFinished ? 1 : 0, 1);
        if (checkRecords) RecordPeaks(600, 1500);
        await SaveManager.Instance.SaveRun(run.CurrentRoom);
        var diskSave = SaveManager.Instance.LoadRunSave();
        Check("The native loader reads the fourth-act save from disk", diskSave.Success ? 1 : 0, 1);
        var loaded = RunState.FromSerializable(diskSave.SaveData ?? throw new InvalidOperationException(diskSave.ErrorMessage));
        Check("Fourth-act map and Settings round-trip in a native save",
            loaded.Acts.Count == 4 && loaded.Act is PippiFourthAct &&
                loaded.Act.GetRoomsDebug().events.Single() is Act4Settings ? 1 : 0, 1);
        var savedPage = typeof(Act4Settings).GetField("SavedPage", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static)!.GetValue(null)!;
        Check("The finished personal settings page survives native serialization",
            (int)savedPage.GetType().GetProperty("Item")!.GetValue(savedPage, [loaded.Players[0]])!, 5);

        if (checkRecords)
        {
            int Peak(string key)
            {
                var field = HarmonyLib.AccessTools.Field(typeof(BanchoStats), key).GetValue(null)!;
                return (int)field.GetType().GetProperty("Item")!.GetValue(field, [loaded.Players[0]])!;
            }
            Check("Act 1 BPM frozen and saved", Peak("BestBpm"), 495);
            Check("Act 1 Combo frozen and saved", Peak("BestCombo"), 816);
        }
        if (alternate || job.Contains("-settings-")) return;
        var encounter = ModelDb.Encounter<PpyEncounter>();
        var architect = ModelDb.Encounter<TheArchitectEventEncounter>();
        int baseHp = light ? 300 : 800;
        for (int partySize = 2; partySize <= 5; partySize++)
        {
            Check($"Act 4 ppy HP for {partySize} players",
                (int)Creature.ScaleHpForMultiplayer(baseHp, encounter, partySize, 3), (int)(baseHp * partySize * 1.35m));
            Check($"The Architect dialogue loads at Act 4 with {partySize} players",
                (int)Creature.ScaleHpForMultiplayer(100, architect, partySize, 3),
                (int)Creature.ScaleHpForMultiplayer(100, architect, partySize, 2));
        }

        if (job.Contains("-compat-")) CheckExternalScaling(encounter);
        await manager.EnterMapCoord(points[3].coord);
        await manager.EnterMapCoord(points[4].coord);
        var spoken = new List<string>();
        void RecordLine(Node node)
        {
            if (node is NSpeechBubbleVfx bubble && HarmonyLib.AccessTools.Field(typeof(NSpeechBubbleVfx), "_text").GetValue(bubble) is string line)
                spoken.Add(line);
        }
        ((SceneTree)Engine.GetMainLoop()).NodeAdded += RecordLine;
        await manager.EnterMapCoord(points[5].coord);
        await WaitFor(() => CombatManager.Instance.IsInProgress && player.PlayerCombatState is { Phase: PlayerTurnPhase.Play }, "ppy combat");
        var combat = player.Creature.CombatState!;
        var boss = combat.Enemies.Single();
        var ppy = (Ppy)boss.Monster!;
        var context = new BlockingPlayerChoiceContext();
        var intent = boss.GetCreatureNode()!.Visuals.GetNode<Marker2D>("%IntentPos");
        Check("The intent anchor clears ppy's head", intent.Position.Y <= -500 ? 1 : 0, 1);
        await CaptureFourthFrame("05-ppy-ready", delay: 1.05);
        var artwork = boss.GetCreatureNode()!.Visuals.GetNode<Node2D>("%Visuals");
        foreach (var pile in new[] { PileType.Draw, PileType.Discard, PileType.Exhaust })
        {
            NCardPileScreen.ShowScreen(pile.GetPile(player), []);
            await WaitFor(() => !artwork.Visible, $"{pile} covers ppy");
            await CaptureFourthFrame("05-pile-" + pile, delay: 0.6);
            NCapstoneContainer.Instance!.Close();
            await WaitFor(() => artwork.IsVisibleInTree(), $"{pile} restores ppy");
        }
        // The Dim and Volume relics can add their own Dexterity during combat setup.
        Check("First Settings stat lands at combat start",
            player.Creature.GetPowerAmount<DexterityPower>() >= (light ? 8 : 10) ? 1 : 0, 1);
        Check("The first bar has its mode-specific base health", boss.MaxHp, light ? 300 : 800);
        await CreatureCmd.SetMaxHp(player.Creature, 50_000_000);
        await CreatureCmd.Heal(player.Creature, 50_000_000);

        var hand = NCombatRoom.Instance!.Ui.Hand;
        async Task CheckMark()
        {
            await WaitFor(() => hand.FindChild("Pippi300Target", true, false) is Node2D { Visible: true },
                "300 places its number over the local hand");
            var targetMarker = hand.GetNode<Node2D>("Pippi300Target");
            Check("300 displays the requested play number",
                targetMarker.GetNode<Label>("Beat").Text == boss.GetPower<PpyTimingPower>()!.DisplayAmount.ToString() ? 1 : 0, 1);
            Check("The approach circle has a drawable area",
                targetMarker.GetNode<Control>("Approach").Size.X > 0 && targetMarker.GetNode<Control>("Approach").Size.Y > 0 ? 1 : 0, 1);
            Check("Only one card has the pink rim", hand.FindChildren("Pippi300Rim", "TextureRect", true, false).Count, 1);
        }
        using var reel = new FourthActCapture();
        if (revised)
        {
            await reel.Cue("reading", .9);
            Check("Reading replaces 300", boss.HasPower<PpyReadingPower>() && !boss.HasPower<PpyTimingPower>() ? 1 : 0, 1);
            int Price(CardModel card) => card.EnergyCost.GetWithModifiers(CostModifiers.All);
            var preview = combat.CreateCard<StrikeIronclad>(player);
            await CardPileCmd.AddGeneratedCardToCombat(preview, PileType.Hand, player);
            var x = combat.CreateCard<Pippi.PippiCode.Cards.Marathon>(player);
            await CardPileCmd.AddGeneratedCardToCombat(x, PileType.Hand, player);
            await reel.Cue("costs", .85);
            Check("First card is unchanged", Price(preview), 1);
            await PlayStrike(4);
            await reel.Cue("raised", 1.15);
            Check("Surcharge after first play", Price(preview), 2);
            await PlayStrike(4);
            Check("Surcharge never compounds", Price(preview), 2);
            Check("X cost remains X", x.EnergyCost.CostsX ? 1 : 0, 1);
            Check("No legacy hand target", hand.FindChild("Pippi300Target", true, false) == null ? 1 : 0, 1);
        }
        else if (!wc) await CheckMark();
        Check("Opening !ban scope", boss.HasPower<PpyBanPower>() ? 1 : 0, wc ? 1 : 0);
        if (revised) Check("Light opening damage", (int)ppy.NextMove.Intents.OfType<AttackIntent>().Single().DamageCalc!(), 24);
        if (wc) Check("Whitecar opening damage", (int)ppy.NextMove.Intents.OfType<AttackIntent>().Single().DamageCalc!(), 108);
        if (revised)
        {
            Check("No Ready in Ranked", boss.HasPower<PpyLifePower>() ? 1 : 0, 0);
            await Hurt(boss.CurrentHp - 1);
            Check("Opening hit reaches one HP", boss.CurrentHp, 1);
            Check("No Ranked lock icon", boss.GetCreatureNode()!.FindChild("PippiReadyLock", true, false) is null ? 1 : 0, 1);
        }
        else
        {
            await Hurt(100000);
            Check("Opening HP floor", boss.CurrentHp, wc ? boss.MaxHp * 9 / 10 : 1);
            await CreatureCmd.Kill(boss);
            Check("Instant kill respects Ready", boss.CurrentHp, wc ? boss.MaxHp * 9 / 10 : 1);
        }
        var performance = boss.GetCreatureNode()!.Visuals.GetNode<Node>("Visuals/PpyPerformance");
        var punchFrame = CaptureFourthFrame("06-ppy-strike", "jab4");
        await MoveTo("CALIBRATE");
        await punchFrame;
        if (revised)
            Check("New turn resets reading", combat.CreateCard<StrikeIronclad>(player).EnergyCost.GetWithModifiers(CostModifiers.All), 1);
        Check("Opening strike lands once", performance.Get("_contacts").AsInt32(), 1);
        Check("The opening move grants the mode-specific Artifact", boss.GetPowerAmount<ArtifactPower>(), wc ? 128 : light ? 6 : 24);
        if (wc)
        {
            async Task Opening(string id)
            {
                var move = ppy.MoveStateMachine!.States[id];
                var play = (Func<IReadOnlyList<Creature>, Task>)HarmonyLib.AccessTools.Field(move.GetType(), "_onPerform").GetValue(move)!;
                await play([player.Creature]);
            }
            await PowerCmd.Remove<ArtifactPower>(player.Creature);
            var first = (MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine.MoveState)ppy.MoveStateMachine!.States["CALIBRATE"];
            var extra = (MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine.MoveState)ppy.MoveStateMachine.States["WARMUP_FINISH"];
            var raw = extra.Intents.OfType<AttackIntent>().Single();
            int Predicted() => ((AttackIntent)HarmonyLib.AccessTools.Method(ModType("Difficulty.TempoForecast"), "Next")
                .Invoke(null, [boss, first, extra, raw])!).GetSingleDamage([player.Creature], boss);
            await PowerCmd.Apply<ArtifactPower>(context, player.Creature, 14, player.Creature, null);
            int protectedDamage = Predicted();
            await PowerCmd.Decrement(player.Creature.GetPower<ArtifactPower>()!);
            Check("Thirteen Artifact charges leave Vulnerable exposed", Predicted() > protectedDamage ? 1 : 0, 1);
            await PowerCmd.Remove<ArtifactPower>(player.Creature);
            int predicted = Predicted();
            var before = player.Creature.Powers.GroupBy(p => p.Id).ToDictionary(g => g.Key, g => g.First().Amount);
            await Opening("CALIBRATE");
            Check("Forecast matches the next attack after the buff and Vulnerable", raw.GetSingleDamage([player.Creature],boss), predicted);
            foreach (var power in new PowerModel[] { ModelDb.Power<WeakPower>(), ModelDb.Power<VulnerablePower>(),
                ModelDb.Power<FrailPower>(), ModelDb.Power<PoisonPower>(), ModelDb.Power<DoomPower>(),
                ModelDb.Power<StrengthPower>(), ModelDb.Power<DexterityPower>() })
            {
                Check("Calibrate " + power.Id, (player.Creature.GetPower(power.Id)?.Amount ?? 0) - before.GetValueOrDefault(power.Id),
                    power is StrengthPower or DexterityPower ? -6 : 5);
                if (player.Creature.GetPower(power.Id) is { } applied) await PowerCmd.Remove(applied);
            }
            Check("Calibrate block", boss.Block, 1000);
            Check("Calibrate Strength", boss.GetPowerAmount<StrengthPower>(), 12);
            int contacts = performance.Get("_contacts").AsInt32();
            await Opening("WARMUP_STREAM");
            Check("Opening stream", performance.Get("_contacts").AsInt32() - contacts, 18);
            await CreatureCmd.SetCurrentHp(boss, boss.MaxHp / 2);
            await PrepareCleanseTest(player, context);
            await Opening("CLEAR_WARMUP");
            Check("First cleanse removes all Intangible", player.Creature.GetPowerAmount<IntangiblePower>(), 0);
            Check("Three layers removed, not the entire ability", player.Creature.GetPowerAmount<HalfTimeModPower>(), 9);
            Check("BPM and Combo survive", player.Creature.HasPower<BpmPower>() && player.Creature.HasPower<ComboPower>() ? 1 : 0, 1);
            await PowerCmd.Remove<HalfTimeModPower>(player.Creature);
            Check("Opening heal", boss.CurrentHp, boss.MaxHp * 65 / 100);
            await Opening("WARMUP_FINISH");
            Check("Opening Ritual", boss.GetPowerAmount<RitualPower>(), 4);
            Check("!ban is active on the first bar", boss.HasPower<PpyBanPower>() ? 1 : 0, wc ? 1 : 0);
            await PowerCmd.Decrement(boss.GetPower<ArtifactPower>()!);
        }
        if (revised)
        {
            Check("Short stream shares Calibrate", ppy.NextMove.Intents.OfType<AttackIntent>().Single().Repeats, 10);
            await MoveTo("CLEAR_WARMUP");
            Check("Calibrate block", boss.Block, 30);
            Check("Short stream reaches the player", performance.Get("_contacts").AsInt32(), 11);
        }
        await PowerCmd.Apply<StrengthPower>(context, boss, 7, boss, null);
        double priorSpeed = Engine.TimeScale;
        if (Environment.GetEnvironmentVariable("PIPPI_ACT4_FRAME_DIR") is { Length: > 0 })
            Engine.TimeScale = 1;
        var fallingFrames = ObservePpyMotion("fall");
        await Hurt(100000);
        if (await fallingFrames is { } fallCount)
            Check("Ten distinct fall cels reached the sprite", fallCount, 10);
        Check("First defeat forecasts Heal and Buff", ppy.NextMove.Id == "RISE" && ppy.NextMove.Intents.Count == 2 ? 1 : 0, 1);
        await CaptureFourthFrame("07-ppy-down");
        var gettingUp = ObservePpyMotion("rise");
        var riseFrame = CaptureFourthFrame("08-ppy-rise", "rise_07");
        await MoveTo(revised ? "TIMING_STREAM" : "TIMING_OPEN");
        if (await gettingUp is { } riseCount)
            Check("Ten distinct rise cels reached the sprite", riseCount, 10);
        await riseFrame;
        Engine.TimeScale = priorSpeed;
        Check("Second bar and clean base Strength", boss.MaxHp, light ? 400 : 1100);
        Check("Strength clears at the phase change", boss.GetPowerAmount<StrengthPower>(), 0);
        if (revised)
        {
            await reel.Cue("rewind", .85);
            Check("Rewind replaces Reading", boss.HasPower<PpyRewindPower>() && !boss.HasPower<PpyReadingPower>() ? 1 : 0, 1);
            Check("Long stream hits", ppy.NextMove.Intents.OfType<AttackIntent>().Single().Repeats, 10);
            var galaxy = combat.CreateCard<Pippi.PippiCode.Cards.GalaxyCollapse>(player);
            CardCmd.Upgrade(galaxy);
            galaxy.BaseReplayCount = 1;
            await PlayerCmd.GainEnergy(10, player);
            await CardPileCmd.AddGeneratedCardToCombat(galaxy, PileType.Hand, player);
            var playPower = new PlayCardAction(galaxy, null);
            manager.ActionQueueSynchronizer.RequestEnqueue(playPower);
            await WaitFor(() => playPower.CompletionTask.IsCompleted, "replayed Galaxy");
            await manager.ActionExecutor.FinishedExecutingActions();
            Check("Both resolutions counted", boss.GetPower<PpyRewindPower>()!.DisplayAmount, 2);
            Check("Replayed power leaves hand", galaxy.Pile == null ? 1 : 0, 1);
            Check("Galaxy applied", player.Creature.HasPower<GalaxyCollapsePower>() ? 1 : 0, 1);
            await PlayStrike(4);
            await MoveTo("TIMING_HEAVY");
            Check("Partial tape across turns", boss.GetPower<PpyRewindPower>()!.DisplayAmount, 3);
            await PlayStrike(4);
            await reel.Cue("four", .5);
            await PlayStrike(4);
            await reel.Cue("return", 1.05);
            Check("One upgraded original returned", player.PlayerCombatState!.Hand.Cards.Count(c => c == galaxy && c.IsUpgraded), 1);
            Check("Replayed effect removed", player.Creature.HasPower<GalaxyCollapsePower>() ? 1 : 0, 0);
            Check("Tape reset", boss.GetPower<PpyRewindPower>()!.DisplayAmount, 0);
            var preview = combat.CreateCard<StrikeIronclad>(player);
            var x = combat.CreateCard<Pippi.PippiCode.Cards.Marathon>(player);
            int Price(CardModel card) => card.EnergyCost.GetWithModifiers(CostModifiers.All);
            Check("Heavy damage", (int)ppy.NextMove.Intents.OfType<AttackIntent>().Single().DamageCalc!(), 42);
            await MoveTo("ENERGY_DOWN");
            Check("Slow beat has three intents", ppy.NextMove.Intents.Count, 3);
            await MoveTo("TIMING_STREAM");
            Check("Slow beat block", boss.Block, 40);
            Check("Slow beat Strength", boss.GetPowerAmount<StrengthPower>(), 1);
            await Hurt(100000);
            await reel.Cue("rise", .35);
            await MoveTo("SPIN_ACCELERATE");
            await reel.Cue("spinner", .9);
            Check("Spinner starts on rise", boss.HasPower<PpySpinnerPower>() && !boss.HasPower<PpyReadingPower>() ? 1 : 0, 1);
            Check("Reading leaves no cost", Price(preview), 1);
            Check("No public lap countdown", boss.GetPower<PpySpinnerPower>()!.DisplayAmount, 0);
            Check("Third bar", boss.MaxHp, 500);
            int Laps() => (int)HarmonyLib.AccessTools.Property(typeof(Ppy), "SpinCircles").GetValue(ppy)!;
            await Hurt(100);
            for (int i = 0; i < 3; i++)
            {
                await reel.Cue("spin"+i, .26);
                await Hurt(1);
            }
            await reel.Cue("accelerate", .48);
            await MoveTo("SPIN_WILD");
            for (int i = 0; i < 5; i++) await Hurt(1);
            Check("Nine hits are short of a lap", Laps(), 0);
            await reel.Cue("lap", .52);
            string[] Effects() => player.Creature.Powers.Select(p => p.Id.Entry + "=" + p.DisplayAmount).ToArray();
            await PowerCmd.Apply<ChimeraPower>(context,player.Creature,2,player.Creature,null);
            var effects = Effects();
            await Hurt(1);
            Check("Tenth hit completes a lap", Laps(), 1);
            await reel.Cue("purge", .88);
            Check("All stacks kept across turns", effects.Except(Effects()).Count(), 0);
            Check("One effect paused", player.Creature.Powers.Count(p=>!combat.IterateHookListeners().Contains(p)), 1);
            Check("Six hits while out of control", ppy.NextMove.Intents.OfType<AttackIntent>().Single().Repeats, 6);
            await MoveTo("SPIN_HEAVY");
            Check("Third phase finisher", (int)ppy.NextMove.Intents.OfType<AttackIntent>().Single().DamageCalc!(), 58);
            await MoveTo("SPIN_ACCELERATE");
            Check("No spinner healing", boss.CurrentHp, 391);
            await Hurt(100000);
            await MoveTo("DEV_STREAM");
            await reel.Cue("developer", .93);
            Check("Last bar", boss.MaxHp, 600);
            Check("Developer replaces ranking", boss.HasPower<PpyDeveloperPower>() && !boss.HasPower<PpyRankingPower>() ? 1 : 0, 1);
            var stream = ppy.NextMove.Intents.OfType<AttackIntent>().Single();
            Check("Twelve hits", stream.Repeats, 12);
            Check("Stream base per hit", (int)stream.DamageCalc!(), 1);
            bool CanUse(CardModel card, AutoPlayType type = AutoPlayType.None) => Hook.ShouldPlay(combat, card, out _, type);
            bool Borrowed() => boss.HasPower<PpyReadingPower>() || boss.HasPower<PpyRewindPower>() || boss.HasPower<PpySpinnerPower>();
            Check("First turn open", CanUse(preview) ? 1 : 0, 1);
            await PlayStrike(5);
            await reel.Cue("stream", .6);
            await MoveTo("DEV_RECOVER");
            Check("Second turn open", CanUse(preview) && CanUse(preview, AutoPlayType.Default) ? 1 : 0, 1);
            Check("No Reading", Borrowed() ? 1 : 0, 0);
            Check("No early growth", boss.MaxHp, 600);
            await Hurt(200);
            int lostHp = boss.CurrentHp;
            await PowerCmd.Apply<WeakPower>(context, boss, 3, player.Creature, null);
            await reel.Cue("heal", .45);
            if (job.Contains("-visual-"))
            {
                var captureTree = (SceneTree)Engine.GetMainLoop();
                var folder = Path.GetDirectoryName(Report!)!;
                var oldSpeed = Engine.TimeScale;
                Engine.TimeScale = 1;
                var card = NCard.Create(combat.CreateCard<Pippi.PippiCode.Cards.Banana>(player))!;
                captureTree.Root.AddChild(card);
                card.UpdateVisuals(PileType.Draw, CardPreviewMode.Normal);
                card.Scale = Vector2.One * 1.6f;
                card.Position = new Vector2(460, 520) - card.Size * .5f;
                double[] times = [.27, .57, .94, 1.34, 1.75, 2.15];
                int frame = 0;
                ulong began = 0;
                void Snapshot()
                {
                    if (boss.MaxHp != 660 || frame == times.Length) return;
                    if (began == 0) began = Time.GetTicksMsec();
                    if ((Time.GetTicksMsec() - began) * .001 < times[frame]) return;
                    using var shot = captureTree.Root.GetTexture().GetImage();
                    Check("Developer frame " + frame, (int)shot.SavePng(Path.Combine(folder, $"growth-{frame++}.png")), 0);
                    if (frame == 1) card.Hide();
                }
                RenderingServer.FramePostDraw += Snapshot;
                try
                {
                    await MoveTo("DEV_HEAVY");
                    await WaitFor(() => frame == times.Length, "Developer and Banana preview");
                }
                finally
                {
                    RenderingServer.FramePostDraw -= Snapshot;
                    Engine.TimeScale = oldSpeed;
                    card.QueueFreeSafely();
                }
            }
            else await MoveTo("DEV_HEAVY");
            await reel.Cue("heavy", 1.10);
            Check("Recover uses the pre-growth maximum", boss.CurrentHp - lostHp, 180);
            Check("Third turn growth", boss.MaxHp, 660);
            Check("Cleanse Weak", boss.HasPower<WeakPower>() ? 1 : 0, 0);
            Check("Recovery Artifact", boss.GetPowerAmount<ArtifactPower>(), 6);
            Check("Recovery Strength", boss.GetPowerAmount<StrengthPower>(), 2);
            Check("Recovery grants no Ritual", boss.GetPowerAmount<RitualPower>(), 0);
            Check("No Rewind", Borrowed() ? 1 : 0, 0);
            Check("Heavy hit base", (int)ppy.NextMove.Intents.OfType<AttackIntent>().Single().DamageCalc!(), 75);
            await MoveTo("DEV_STREAM");
            await reel.Cue("heavyDone", 1.1);
            reel.Dispose();
            Check("No Spinner", Borrowed() ? 1 : 0, 0);
            Check("Fourth turn open", CanUse(preview) ? 1 : 0, 1);
            await MoveTo("DEV_RECOVER");
            await Hurt(220);
            lostHp = boss.CurrentHp;
            await MoveTo("DEV_HEAVY");
            Check("Second recovery uses grown HP", boss.CurrentHp - lostHp, 198);
            Check("Sixth turn compounds", boss.MaxHp, 726);
            Check("Strength stacks per recovery", boss.GetPowerAmount<StrengthPower>(), 4);
            await MoveTo("DEV_STREAM");
        }
        else
        {
            if (wc)
            {
                await Hurt(100000);
                Check("Second Ready floor", boss.CurrentHp, boss.MaxHp * 9 / 10);
                Check("Only unspent Artifact survives", boss.GetPowerAmount<ArtifactPower>(), 127);
                Check("Ritual persists into bar two", boss.GetPowerAmount<RitualPower>(), 4);
                await CreatureCmd.Heal(boss, boss.MaxHp);
            }
            await MoveTo("TIMING_STREAM");
            if (wc)
            {
                Check("Opening drain has expired", player.Creature.HasPower<PpyDrainEnergyPower>() ? 1 : 0, 0);
                var drain = await PowerCmd.Apply<PpyDrainEnergyPower>(context, player.Creature, 2, boss, null);
                Check("Whitecar opening draw reduction", (int)drain!.ModifyHandDraw(player, 8), 5);
                await PowerCmd.Remove(drain);
            }
            int contactsBeforeStream = performance.Get("_contacts").AsInt32();
            int beatsBeforeStream = performance.Get("_beats").AsInt32();
            Check("Only Whitecar retains timing in replay", boss.HasPower<PpyTimingPower>() ? 1 : 0, wc ? 1 : 0);
            Check("Only Whitecar forces a turn end", boss.HasPower<PpyBanPower>() ? 1 : 0, wc ? 1 : 0);
            // NCard itself is zero-sized. Check the visible cue, not only the power on ppy.
            if (wc) await CheckMark();
            var attack = combat.CreateCard(ModelDb.Card<StrikeIronclad>(), player);
            attack.DynamicVars.Damage.BaseValue = decimal.Floor(boss.MaxHp * 0.78m);
            await CardPileCmd.AddGeneratedCardToCombat(attack, PileType.Hand, player);
            var action = new PlayCardAction(attack, boss);
            manager.ActionQueueSynchronizer.RequestEnqueue(action);
            await WaitFor(() => action.State.ToString() is "Finished" or "Canceled", "!ban test card resolves");
            ReportLine($"Threshold play {action.State}, HP {boss.CurrentHp}/{boss.MaxHp}, turn {player.PlayerCombatState!.TurnNumber}, next {ppy.NextMove.Id}");
            if (!wc)
            {
                Check("Crossing lines preserves player control", ppy.NextMove.Id == "TIMING_STREAM" ? 1 : 0, 1);
                await MoveTo("REPLAY");
            }
            await WaitFor(() => player.PlayerCombatState!.TurnNumber > 3 && ppy.NextMove.Id == "REPLAY" &&
                player.PlayerCombatState.Phase == PlayerTurnPhase.Play, "threshold attack resolves and !ban advances once");
            Check("A single attack crosses both lines and leaves the boss alive", boss.CurrentHp * 3 <= boss.MaxHp && boss.IsAlive ? 1 : 0, 1);
            Check("Every timing hit moves the hands", performance.Get("_beats").AsInt32() - beatsBeforeStream, wc ? 16 : 12);
            Check("Every timing hit reaches its target", performance.Get("_contacts").AsInt32() - contactsBeforeStream, wc ? 16 : 12);
            Check("The intended stream was executed before Replay", ppy.NextMove.Id == "REPLAY" ? 1 : 0, 1);
            await Hurt(100000);
            await MoveTo("SPIN_OPEN");
            await WaitFor(() => hand.FindChild("Pippi300Target", true, false) == null &&
                hand.FindChild("Pippi300Rim", true, false) == null, "300 clears the marker and rim after the phase change");
            Check("Third bar has the approved HP", boss.MaxHp, light ? 500 : 1400);
            Check("!ban survives into the spinner", boss.HasPower<PpyBanPower>() ? 1 : 0, wc ? 1 : 0);
            int inherited = boss.GetPowerAmount<RitualPower>();
            if (wc) Check("A missed beat grants persistent Ritual", inherited >= 14 ? 1 : 0, 1);
            await MoveTo("SPIN_ACCELERATE");
            if (wc) Check("Spinner acceleration attack", (int)ppy.NextMove.Intents.OfType<AttackIntent>().Single().DamageCalc!(), 100);
            int unit = (int)Math.Ceiling(boss.MaxHp * (wc ? 0.12m : 0.15m));
            if (wc)
            {
                await PlayStrike((int)Math.Ceiling(boss.MaxHp * .31m));
                await WaitFor(() => ppy.NextMove.Id == "SPIN_FINISH" && player.PlayerCombatState?.Phase == PlayerTurnPhase.Play,
                    "third bar has fresh !ban thresholds");
                Check("Third-bar !ban executes acceleration", 1, 1);
            }
            else
            {
                await Hurt(2 * unit);
                await MoveTo("SPIN_FINISH");
            }
            if (wc) Check("Spinner Ritual", boss.GetPowerAmount<RitualPower>(), inherited + 25);
            await Hurt(2 * unit);
            Check("Two sections at two rotations forecast a stun", ppy.NextMove.Intents.Single() is StunIntent ? 1 : 0, 1);
            await MoveTo("SPIN_HEAVY");
            if (wc) Check("Whitecar spinner finisher", (int)ppy.NextMove.Intents.OfType<AttackIntent>().Single().DamageCalc!(), 180);
            Check("Spinner bonus by mode", boss.HasPower<PpySpinBonusPower>() ? 1 : 0, 1);
            await Hurt(100000);
            await MoveTo("RANK_OPEN");
            int expectedFinal = light ? 600 : 1700;
            if (wc) Check("Spinner Ritual survives", boss.GetPowerAmount<RitualPower>(), inherited + 25);
            Check("!ban persists into the final bar", boss.HasPower<PpyBanPower>() ? 1 : 0, wc ? 1 : 0);
            Check("Final bar has the approved HP", boss.MaxHp, expectedFinal);
            if (player.GetRelic<BanchoKick>() == null)
                await RelicCmd.Obtain<BanchoKick>(player);
            await MoveTo("RANK_STREAM");
            Check("No Hardened Shell", boss.GetPowerAmount<HardenedShellPower>(), 0);
            Check("No passive Combo drain", boss.GetPowerAmount<PpyComboDrainPower>(), 0);
            await PlayStrike(11);
            Check("Attack damage is recorded during the final phase", boss.CurrentHp < boss.MaxHp ? 1 : 0, 1);
            if (wc) await PowerCmd.Apply<ArtifactPower>(context, player.Creature, 20, player.Creature, null);
            await MoveTo("UNBAN");
            if (wc)
            {
                Check("Rank stream strips Artifact", player.Creature.GetPowerAmount<ArtifactPower>(), 0);
                Check("Rank stream gives Vulnerable", player.Creature.GetPowerAmount<VulnerablePower>() > 0 ? 1 : 0, 1);
            }
            await MoveTo("RANK_HEAVY");
            var penalty = player.Creature.GetPower<PpyScorePenaltyPower>();
            var penaltyPreview = combat.CreateCard(ModelDb.Card<StrikeIronclad>(), player);
            await CardPileCmd.AddGeneratedCardToCombat(penaltyPreview, PileType.Hand, player);
            Check("!unban applies a player debuff", penalty != null ? 1 : 0, 1);
            Check("!unban adds one to the recorded Attack's cost", penaltyPreview.EnergyCost.GetWithModifiers(CostModifiers.All), 2);
            var penaltyText = penalty?.SmartDescription;
            if (penaltyText != null)
                penalty!.DynamicVars.AddTo(penaltyText);
            Check("!unban names the affected card", penaltyText?.GetFormattedText().Contains(penaltyPreview.Title) == true ? 1 : 0, 1);
            if (wc)
            {
                Check("Unaffected attack damage", (int)penalty!.ModifyDamageMultiplicative(boss, 10, ValueProp.Move, player.Creature, penaltyPreview, null), 1);
                int strength = boss.GetPowerAmount<StrengthPower>();
                Check("Heavy base plus native Strength", (int)ppy.NextMove.Intents.OfType<AttackIntent>().Single().DamageCalc!() + strength,
                    strength * boss.GetPowerAmount<RitualPower>() * 10);
            }
            await MoveTo("RANK_CLEANSE");
            Check("!unban expires at the end of its player turn", player.Creature.HasPower<PpyScorePenaltyPower>() ? 1 : 0, 0);
            {
                await MoveTo("RANK_SHIELD");
                await MoveTo("RANK_REPEAT");
            }
            // Light Kick is now an active card recovery relic. Only passive Kick halves Block.
            int shield = wc ? 100 : light ? 38 : 70;
            Check("The final shield reflects this mode's Kick", boss.Block, light ? shield : (shield + 1) / 2);
            if (wc)
            {
                Check("Final shield grants Intangible", boss.HasPower<IntangiblePower>() ? 1 : 0, 1);
                await MoveTo("RANK_STREAM");
                Check("Intangible expires after protecting one player turn", boss.HasPower<IntangiblePower>() ? 1 : 0, 0);
                Check("Two Ritual grants after spinner", boss.GetPowerAmount<RitualPower>(), inherited + 25 + (light ? 4 : 2));
                await VerifyFinalExtras(ppy, player, context, activeKick: light);
            }
        }
        await CreatureCmd.LoseBlock(context, boss, boss.Block, null);
        // Watch the same sprite from the killing blow through the exit.
        var finalBody = artwork.GetNode<Sprite2D>("Body");
        var exitFrames = new List<string>();
        var tree = (SceneTree)Engine.GetMainLoop();
        bool complaint = false, reply = false;
        string lastQuestion = new MegaCrit.Sts2.Core.Localization.LocString("events", "PIPPI_PPY.DEFEAT").GetFormattedText();
        string lastReply = new MegaCrit.Sts2.Core.Localization.LocString("events", "PIPPI_PPY.REPLY").GetFormattedText();
        void ObserveExit()
        {
            complaint |= ContainsBubble(tree, lastQuestion);
            reply |= ContainsBubble(tree, lastReply);
            if (!GodotObject.IsInstanceValid(finalBody) || !finalBody.IsVisibleInTree()) return;
            var path = finalBody.Texture?.ResourcePath;
            if (!string.IsNullOrEmpty(path) && exitFrames.LastOrDefault() != path)
                exitFrames.Add(path);
        }
        tree.ProcessFrame += ObserveExit;
        try
        {
            await PlayStrike(100000);
            await WaitFor(() => !CombatManager.Instance.IsInProgress, "final ppy victory");
        }
        finally { tree.ProcessFrame -= ObserveExit; }
        Check("Both farewell lines appear before the escape ends", complaint && reply ? 1 : 0, 1);
        int last = -1;
        foreach (string cel in new[] { "fall_10", "rise_10", "pivot", "run_4" })
        {
            int next = exitFrames.FindIndex(path => path.EndsWith("/ppy_" + cel + ".png", StringComparison.Ordinal));
            Check("Same actor reaches " + cel + " in order", next > last ? 1 : 0, 1);
            last = next;
        }
        await WaitFor(() => NOverlayStack.Instance?.Peek() is NRewardsScreen, "final rewards");
        var rewards = (NRewardsScreen)NOverlayStack.Instance!.Peek()!;
        var proceed = (NClickableControl)HarmonyLib.AccessTools.Field(typeof(NRewardsScreen), "_proceedButton").GetValue(rewards)!;
        await WaitFor(() => proceed.IsEnabled, "final proceed enabled");
        proceed.ForceClick();
        await WaitFor(() => run.CurrentRoom is EventRoom { CanonicalEvent: TheArchitect }, "native Architect after ppy");
        Check("Next opens the original Architect room", 1, 1);
        tree.NodeAdded -= RecordLine;
        foreach (var key in new[]{"FOUND","WHERE","SILENCE","DEFEAT","REPLY"})
            Check("Story line "+key, spoken.Contains(new MegaCrit.Sts2.Core.Localization.LocString("events","PIPPI_PPY."+key).GetFormattedText()) ? 1 : 0, 1);
        if (Environment.GetEnvironmentVariable("PIPPI_REPLAY_SUITE")?.Contains("-intro-") == true)
        {
            foreach (var key in new[]{"0.ancient","1.char","2.ancient","3.char","4.ancient"})
            {
                var line = new MegaCrit.Sts2.Core.Localization.LocString("ancients","THE_ARCHITECT.talk.PIPPI-PIPPI.0-"+key).GetFormattedText();
                await WaitFor(() => ContainsBubble(tree,line), "first Architect conversation "+key);
                Check("Architect line "+key, 1, 1);
                if (key != "4.ancient") await ChooseFourth(0);
            }
            await CaptureFourthFrame("09-architect",delay:.9);
        }

        Task Hurt(int damage) => CreatureCmd.Damage(context, new[] { boss }, damage,
            ValueProp.Unpowered | ValueProp.Unblockable, player.Creature, null, null);

        async Task PlayStrike(int damage)
        {
            await PlayerCmd.GainEnergy(3, player);
            var strike = combat.CreateCard(ModelDb.Card<StrikeIronclad>(), player);
            strike.DynamicVars.Damage.BaseValue = damage;
            await CardPileCmd.AddGeneratedCardToCombat(strike, PileType.Hand, player);
            var play = new PlayCardAction(strike, boss);
            manager.ActionQueueSynchronizer.RequestEnqueue(play);
            await WaitFor(() => play.State.ToString() is "Finished" or "Canceled", "actual strike resolves");
            if (play.State.ToString() != "Finished")
                throw new InvalidOperationException("Test attack was canceled");
            await manager.ActionExecutor.FinishedExecutingActions();
        }

        async Task MoveTo(string? move)
        {
            int turn = player.PlayerCombatState!.TurnNumber;
            CombatManager.Instance.SetReadyToEndTurn(player, canBackOut: false);
            await WaitFor(() => player.PlayerCombatState is { Phase: PlayerTurnPhase.Play } playerTurn &&
                playerTurn.TurnNumber > turn, "ppy turn " + (move ?? ppy.NextMove.Id));
            if (Environment.GetEnvironmentVariable("PIPPI_QA_COMPARE_HAND") == "1")
            {
                // Test observation only. Let the draw tweens finish before this script
                // immediately forces another turn. Compare identities, including duplicates.
                var scene = (SceneTree)Engine.GetMainLoop();
                await scene.ToSignal(scene.CreateTimer(.55, ignoreTimeScale: true), SceneTreeTimer.SignalName.Timeout);
                var models = player.PlayerCombatState!.Hand.Cards;
                var shown = NCombatRoom.Instance!.Ui.Hand.ActiveHolders.Select(h => h.CardNode?.Model).ToArray();
                bool same = shown.Length == models.Count && models.All(c => shown.Count(x => ReferenceEquals(x,c)) == 1);
                Check("Settled hand matches every card at turn " + (turn + 1), same ? 1 : 0, 1);
            }
            if (move != null)
            {
                ReportLine("NEXT " + ppy.NextMove.Id);
                Check("Native move order reaches " + move, ppy.NextMove.Id == move ? 1 : 0, 1);
                if (ppy.NextMove.Id != move)
                    throw new InvalidOperationException("Expected " + move + ", saw " + ppy.NextMove.Id);
            }
        }
    }

    private static void CheckExternalScaling(EncounterModel encounter)
    {
        var other = new HarmonyLib.Harmony("pippi.test.thirdparty.scaling");
        var hp = HarmonyLib.AccessTools.Method(typeof(Creature), nameof(Creature.ScaleHpForMultiplayer));
        var scale = HarmonyLib.AccessTools.Method(typeof(MultiplayerScalingModel), nameof(MultiplayerScalingModel.GetMultiplayerScaling));
        int Scaled() => (int)Creature.ScaleHpForMultiplayer(300m, encounter, 2, 3);
        foreach (var target in new[] { hp, scale })
        {
            try
            {
                other.Patch(target, postfix: new HarmonyLib.HarmonyMethod(typeof(ReplayCheck), nameof(DoubleForTest)));
                Check("External scaling takes precedence " + target.Name, Scaled(), 1560);
            }
            finally { other.Unpatch(target, HarmonyLib.HarmonyPatchType.Postfix, other.Id); }
            Check("Pippi scaling resumes after unpatch", Scaled(), 810);
        }
    }

    private static void DoubleForTest(ref decimal __result) => __result *= 2;

    private sealed class FourthActCapture : IDisposable
    {
        private readonly SceneTree _tree = (SceneTree)Engine.GetMainLoop();
        private readonly double _speed = Engine.TimeScale;
        private string? _folder;
        private int _frames;

        internal FourthActCapture()
        {
            if (Environment.GetEnvironmentVariable("PIPPI_REPLAY_SUITE") != "light-demo-act4") return;
            _folder = Environment.GetEnvironmentVariable("PIPPI_ACT4_FRAME_DIR");
            if (_folder == null) return;
            Engine.TimeScale = 1;
            _tree.ProcessFrame += Save;
        }

        private void Save()
        {
            if (_folder == null || _frames >= 8000) return;
            using var image = _tree.Root.GetTexture().GetImage();
            if (image != null && !image.IsEmpty() &&
                image.SaveJpg(Path.Combine(_folder, $"boss{_frames:D4}.jpg"), .98f) == Error.Ok) _frames++;
        }

        internal async Task Cue(string name, double hold)
        {
            if (_folder == null) return;
            ReportLine($"SHOT {_frames} {name}");
            await _tree.ToSignal(_tree.CreateTimer(hold), SceneTreeTimer.SignalName.Timeout);
        }

        public void Dispose()
        {
            if (_folder == null) return;
            _tree.ProcessFrame -= Save;
            _folder = null;
            Engine.TimeScale = _speed;
            Check("Captured the complete fight", _frames is > 900 and < 8000 ? 1 : 0, 1);
        }
    }

    private static bool FourthOptionVisible() =>
        NEventRoom.Instance?.Layout is NCombatEventLayout layout && layout.OptionButtons.Any(button => button.IsVisibleInTree());

    private static async Task<int?> ObservePpyMotion(string name)
    {
        if (Environment.GetEnvironmentVariable("PIPPI_ACT4_FRAME_DIR") is not { Length: > 0 })
            return null;
        var textures = new HashSet<string>(StringComparer.Ordinal);
        string prefix = "/ppy_" + name + "_";
        var figure = NCombatRoom.Instance!.CreatureNodes.Single(node => node.Entity.Monster is Ppy)
            .Visuals.GetNode<Sprite2D>("Visuals/Body");
        await WaitFor(() =>
        {
            var path = figure.Texture?.ResourcePath;
            if (path?.Contains(prefix, StringComparison.Ordinal) != true)
                return false;
            textures.Add(path);
            return path.EndsWith(prefix + "10.png", StringComparison.Ordinal);
        }, name + " cel sequence");
        if (textures.Count != 10)
            ReportLine("Observed " + name + " cels " + string.Join(", ", textures.Select(Path.GetFileName)));
        return textures.Count;
    }

    private static bool ContainsBubble(SceneTree tree, string expected)
    {
        return Contains(tree.Root);

        bool Contains(Node node) => node is NSpeechBubbleVfx bubble &&
            bubble.GetNode<RichTextLabel>("%Text").Text.Contains(expected, StringComparison.Ordinal) ||
            node.GetChildren().Any(Contains);
    }

    private static async Task CaptureFourthFrame(string name, string? pose = null, double delay = 0.32)
    {
        if (Environment.GetEnvironmentVariable("PIPPI_ACT4_FRAME_DIR") is not { Length: > 0 } directory)
            return;
        var tree = (SceneTree)Engine.GetMainLoop();
        if (name == "02-map" && NMapScreen.Instance is { } map && !map.IsVisibleInTree())
            map.Open();
        if (pose != null)
        {
            string suffix = $"/ppy_{pose}.png";
            await WaitFor(() =>
            {
                var texture = NCombatRoom.Instance?.CreatureNodes.FirstOrDefault(node => node.Entity.Monster is Ppy)
                    ?.Visuals.GetNodeOrNull<Sprite2D>("Visuals/Body")?.Texture;
                return texture is AtlasTexture ? texture.ResourceName == pose
                    : texture?.ResourcePath.EndsWith(suffix, StringComparison.Ordinal) == true;
            }, "capture pose " + pose);
        }
        else
        {
            await tree.ToSignal(tree.CreateTimer(delay), SceneTreeTimer.SignalName.Timeout);
        }
        await tree.ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
        if (name == "02-map" && NMapScreen.Instance?.GetNodeOrNull<NMapBg>("%MapBg") is { } paper)
        {
            foreach (var strip in paper.GetChildren().OfType<TextureRect>())
                ReportLine($"Map texture {strip.Name} {strip.GetGlobalRect()} {strip.StretchMode}");
        }
        using var frame = tree.Root.GetTexture().GetImage();
        Check("Rendered " + name, frame.SavePng(Path.Combine(directory, name + ".png")) == Error.Ok ? 1 : 0, 1);
        if (name == "02-map" && RunManager.Instance.DebugOnlyGetState()?.CurrentRoom is not MapRoom)
            NMapScreen.Instance?.Close();
    }

    private static async Task ChooseFourth(int index)
    {
        var sync = RunManager.Instance.EventSynchronizer;
        sync.ChooseLocalOption(index);
        await sync.AwaitPendingOptionTasks();
    }
}
