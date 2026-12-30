using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Combat.History.Entries;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.CardRewardAlternatives;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Map;
using MegaCrit.Sts2.Core.Modding;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Acts;
using MegaCrit.Sts2.Core.Models.Encounters;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.TestSupport;
using MegaCrit.Sts2.Core.Unlocks;
using MegaCrit.Sts2.Core.ValueProps;
using Pippi.PippiCode.Cards;
using Pippi.PippiCode.Powers;
using Environment = System.Environment;
using PippiCharacter = Pippi.PippiCode.Character.Pippi;
using Stream = Pippi.PippiCode.Cards.Stream;

[ModInitializer(nameof(Initialize))]
public static partial class ReplayCheck
{
    private static readonly string? Report = Environment.GetEnvironmentVariable("PIPPI_REPLAY_REPORT");
    private static int failures;

    public static void Initialize()
    {
        if (!string.IsNullOrWhiteSpace(Report) &&
            ProjectSettings.GetSetting("application/config/custom_user_dir_name").AsString() is "PippiBalanceCheck" or "PippiReplayCheck")
            Callable.From(Run).CallDeferred();
    }

    private static void ReportLine(string line) => File.AppendAllText(Report!, line + Environment.NewLine);
    private static void Check(string label, int actual, int expected)
    {
        ReportLine($"{(actual == expected ? "PASS" : "FAIL")} {label}: {actual} (expected {expected})");
        if (actual != expected)
            failures++;
    }

    private static async Task WaitFor(Func<bool> condition, string label)
    {
        var tree = (SceneTree)Engine.GetMainLoop();
        ulong deadline = Time.GetTicksMsec() + 25000;
        while (!condition())
        {
            if (Time.GetTicksMsec() >= deadline)
                throw new TimeoutException(label);
            await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
        }
    }

    private static async void Run()
    {
        try
        {
            AudioServer.SetBusMute(0, true);
            Engine.TimeScale = 4;
            string suite = Environment.GetEnvironmentVariable("PIPPI_REPLAY_SUITE") ?? "combat";
            ReportLine("START " + suite);
            await WaitFor(() => NGame.Instance != null, "Game node");
            var game = NGame.Instance!;
            await game.GameStartupComplete;
            // Startup can finish one frame before the common asset session is queued.
            // Avoid starting a run or quitting in the middle of that background load.
            var sceneTree = (SceneTree)Engine.GetMainLoop();
            for (int i = 0; i < 2; i++)
                await sceneTree.ToSignal(sceneTree, SceneTree.SignalName.ProcessFrame);
            await WaitFor(() => !NAssetLoader.Instance.IsProcessing(), "initial asset preload");
            MegaCrit.Sts2.Core.Saves.SaveManager.Instance.Progress.MarkFtueAsComplete("combat_rules_ftue");
            MegaCrit.Sts2.Core.Saves.SaveManager.Instance.Progress.MarkFtueAsComplete("shuffle_ftue");
            var lightSetting = typeof(PippiCharacter).Assembly.GetType("Pippi.PippiCode.Settings.PippiAudioSettings")!.GetProperty("LightMode")!;
            bool modeHud = suite.EndsWith("-mode-hud", StringComparison.Ordinal);
            if (modeHud) VerifyModeMenu(suite.Contains("-english-"));
            if (suite == "light-catalog")
                Check("Fresh settings select Ranked", (bool)lightSetting.GetValue(null)! ? 1 : 0, 1);
            if (suite is "light-visual-148-settings" or "light-visual-english-148-settings")
            {
                await Settings148();
                ReportLine("DONE failures=" + failures);
                sceneTree.Quit(failures == 0 ? 0 : 1);
                return;
            }
            bool light = suite.StartsWith("light", StringComparison.Ordinal);
            bool opening = suite.EndsWith("-opening", StringComparison.Ordinal);
            bool twins = suite.EndsWith("-twins", StringComparison.Ordinal) || suite.EndsWith("-portraits", StringComparison.Ordinal);
            MegaCrit.Sts2.Core.Localization.LocString? menuHint = null;
            if (opening)
            {
                lightSetting.SetValue(null, !light);
                menuHint = ModelDb.Power<BpmPower>().Description;
                menuHint.GetFormattedText();
            }
            lightSetting.SetValue(null, light);
            if (suite is "light-trial-party" or "light-performer-party-2" or "normal-performer-party-2" or "light-performer-party-5" ||
                suite.StartsWith("light-chirou-party-") || suite.StartsWith("light-ppy-party-"))
            {
                string[] parts = suite.Split('-');
                await CheckParty(game, parts[1], parts[1] == "trial" ? 4 : int.Parse(parts[^1]));
                ReportLine("DONE failures=" + failures);
                sceneTree.Quit(failures == 0 ? 0 : 1);
                return;
            }
            if (suite.StartsWith("summit-story-"))
            {
                await VerifySummitStory(game, suite.Contains("-auto"));
                ReportLine("DONE failures=" + failures);
                ((SceneTree)Engine.GetMainLoop()).Quit(failures == 0 ? 0 : 1);
                return;
            }
            if (suite.StartsWith("encounter-settings-"))
            {
                await VerifyEncounterSettings(game, suite.EndsWith("-skip"));
                ReportLine("DONE failures=" + failures);
                ((SceneTree)Engine.GetMainLoop()).Quit(failures == 0 ? 0 : 1);
                return;
            }
            if(suite.StartsWith("bossoption-")){
                await VerifyBossOption(game,suite);
                ReportLine("DONE failures="+failures);
                ((SceneTree)Engine.GetMainLoop()).Quit(failures==0?0:1);
                return;
            }
            if (suite is "light-authored-defeats" or "normal-authored-defeats" or "light-authored-defeats-fast")
            {
                await VerifyAuthoredDefeats(game, suite == "light-authored-defeats-fast");
                ReportLine("DONE failures=" + failures);
                ((SceneTree)Engine.GetMainLoop()).Quit(failures == 0 ? 0 : 1);
                return;
            }
            if(suite.Contains("-finale-"))
            {
                await VerifyFinale(game,light,suite.Split("-finale-")[1]);
                ReportLine("DONE failures="+failures);
                ((SceneTree)Engine.GetMainLoop()).Quit(failures==0?0:1);
                return;
            }
            if(suite.Contains("-elite2-"))
            {
                await VerifyHiveElites(game,light,suite.Split("-elite2-")[1]);
                ReportLine("DONE failures="+failures);
                ((SceneTree)Engine.GetMainLoop()).Quit(failures==0?0:1);
                return;
            }
            if(suite.Contains("-hive-"))
            {
                await VerifyHive(game,light,suite.Split("-hive-")[1]);
                ReportLine("DONE failures="+failures);
                ((SceneTree)Engine.GetMainLoop()).Quit(failures==0?0:1);
                return;
            }
            if (suite.Contains("-card-view-"))
            {
                await VerifyChoiceCardView(game, light, suite);
                ReportLine("DONE failures=" + failures);
                ((SceneTree)Engine.GetMainLoop()).Quit(failures == 0 ? 0 : 1);
                return;
            }
            if (suite.Contains("-menu-") && !suite.StartsWith("light-entry-", StringComparison.Ordinal))
            {
                await VerifyMenu(game,light,suite.Split("-menu-")[1]);
                ReportLine("DONE failures=" + failures);
                ((SceneTree)Engine.GetMainLoop()).Quit(failures==0?0:1);
                return;
            }
            if (suite.Contains("-rattle-"))
            {
                await VerifyRattle(game,light,suite.Split("-rattle-")[1]);
                ReportLine("DONE failures=" + failures);
                ((SceneTree)Engine.GetMainLoop()).Quit(failures==0?0:1);
                return;
            }
            if (suite.Contains("-ensemble-"))
            {
                if (suite=="light-ensemble-spring-both")
                {
                    await VerifyEnsemble(game,true,"spring-base");
                    await game.ReturnToMainMenu();
                    lightSetting.SetValue(null,false);
                    await VerifyEnsemble(game,false,"spring");
                }
                else await VerifyEnsemble(game, light, suite.Split("-ensemble-")[1]);
                ReportLine("DONE failures=" + failures);
                ((SceneTree)Engine.GetMainLoop()).Quit(failures == 0 ? 0 : 1);
                return;
            }
            if (suite == "light-drum-reference")
            {
                await RecordDrumReference(game);
                ReportLine("DONE failures=" + failures);
                ((SceneTree)Engine.GetMainLoop()).Quit(failures == 0 ? 0 : 1);
                return;
            }
            if (suite is "light-drums" or "normal-drums" or "light-drums-both")
            {
                await VerifyDrums(game, light);
                if (suite == "light-drums-both")
                {
                    await game.ReturnToMainMenu();
                    lightSetting.SetValue(null, false);
                    await VerifyDrums(game, false);
                }
                ReportLine("DONE failures=" + failures);
                ((SceneTree)Engine.GetMainLoop()).Quit(failures == 0 ? 0 : 1);
                return;
            }
            if (suite is "light-approach-bug" or "normal-approach-bug" or "light-approach-bug-both")
            {
                await VerifyApproachBugs(game, light);
                if (suite == "light-approach-bug-both")
                {
                    await game.ReturnToMainMenu();
                    lightSetting.SetValue(null, false);
                    await VerifyApproachBugs(game, false);
                }
                ReportLine("DONE failures=" + failures);
                ((SceneTree)Engine.GetMainLoop()).Quit(failures == 0 ? 0 : 1);
                return;
            }
            if (suite.EndsWith("-lazer-story", StringComparison.Ordinal))
            {
                await VerifyLazerStory(game, light);
                ReportLine("DONE failures=" + failures);
                ((SceneTree)Engine.GetMainLoop()).Quit(failures == 0 ? 0 : 1);
                return;
            }
            if (suite.EndsWith("-act4", StringComparison.Ordinal))
            {
                await VerifyFourthAct(game, light);
                ReportLine("DONE failures=" + failures);
                ((SceneTree)Engine.GetMainLoop()).Quit(failures == 0 ? 0 : 1);
                return;
            }
            if (suite.Contains("-yuzu", StringComparison.Ordinal))
            {
                await VerifyYuzu(game, suite, light);
                ReportLine("DONE failures=" + failures);
                ((SceneTree)Engine.GetMainLoop()).Quit(failures == 0 ? 0 : 1);
                return;
            }
            if (suite.Contains("-mocha", StringComparison.Ordinal))
            {
                await VerifyMocha(game, suite, light);
                ReportLine("DONE failures=" + failures);
                ((SceneTree)Engine.GetMainLoop()).Quit(failures == 0 ? 0 : 1);
                return;
            }
            if (suite == "light-twins-mixed")
            {
                await VerifyMixedTwins();
                ReportLine("DONE failures=" + failures);
                ((SceneTree)Engine.GetMainLoop()).Quit(failures == 0 ? 0 : 1);
                return;
            }
            if (suite == "light-network")
            {
                VerifyHostMode();
                ReportLine("DONE failures=" + failures);
                ((SceneTree)Engine.GetMainLoop()).Quit(failures == 0 ? 0 : 1);
                return;
            }
            if (suite is "assets" or "assets-skin")
            {
                VerifyPortableAssets(suite == "assets-skin");
                await VerifyPlayerVisuals();
                ReportLine("DONE failures=" + failures);
                ((SceneTree)Engine.GetMainLoop()).Quit(failures == 0 ? 0 : 1);
                return;
            }
            var player = suite is "foreign-ooparts" or "light-music-mixed-host" or "foreign-mode-hud"
                ? Player.CreateForNewRun<MegaCrit.Sts2.Core.Models.Characters.Ironclad>(UnlockState.all, 1)
                : Player.CreateForNewRun<PippiCharacter>(UnlockState.all, 1);
            IReadOnlyList<ModifierModel> modifiers = suite is "light-custom-opening" or "normal-custom-mode-hud" or "light-custom-mode-hud"
                ? [ModelDb.Modifier<MegaCrit.Sts2.Core.Models.Modifiers.AllStar>().ToMutable()] : [];
            if (suite is "light-chart-pair" or "light-music-pair" or "light-music-relics-pair" or "normal-music-pair" or "normal-music-relics-pair" or "light-r3-potions-pair" or "normal-r3-potions-pair" or "light-pp-experience-pair" or "light-pp-experience-mixed" or "light-music-mixed-host" or "light-pair-guard-r3-bancho" or "light-145-ban")
            {
                PrepareChartPair();
                if (light)
                    modifiers=[ModelDb.Modifier<Pippi.PippiCode.Character.PippiLightRules>().ToMutable()];
            }
            if (suite == "light-relic29-pitting-pair")
            {
                PrepareRelic29Pair();
                modifiers=[ModelDb.Modifier<Pippi.PippiCode.Character.PippiLightRules>().ToMutable()];
            }
            await game.StartNewSingleplayerRun(player, false,
                [ModelDb.Act<Overgrowth>(), ModelDb.Act<Hive>(), ModelDb.Act<Glory>()], modifiers,
                opening || twins ? OpeningSeed(twins || modifiers.Count > 0) : "REPLAYCHECK",
                (twins && !light) || suite.EndsWith("-balance",StringComparison.Ordinal) ? GameMode.Standard : GameMode.Dread, false, 10, null);
            if (suite == "light-visual-148-settings-run")
            {
                await RunSettings148();
                ReportLine("DONE failures=" + failures);
                sceneTree.Quit(failures == 0 ? 0 : 1);
                return;
            }
            if (suite.EndsWith("-defeat-layers"))
            {
                await VerifyDefeatLayers(player, suite.Contains("-visual-"));
                ReportLine("DONE failures=" + failures);
                sceneTree.Quit(failures == 0 ? 0 : 1);
                return;
            }
            if (suite.StartsWith("light-146-") || suite.StartsWith("normal-146-"))
            {
                await CheckAncientFixes(player, suite);
                ReportLine("DONE failures=" + failures);
                sceneTree.Quit(failures == 0 ? 0 : 1);
                return;
            }
            if (suite.StartsWith("light-145-"))
            {
                var picker = new Choices { Count = 1 };
                using var selection = RunManager.Instance.CardSelectorStack.UseSelector(player, picker);
                await new CombatCheck(player, picker).Check145(suite);
                ReportLine("DONE failures=" + failures);
                sceneTree.Quit(failures == 0 ? 0 : 1);
                return;
            }
            if (suite.Contains("-event-rework-"))
            {
                await VerifyEventRework(player, suite, light);
                ReportLine("DONE failures=" + failures);
                sceneTree.Quit(failures == 0 ? 0 : 1);
                return;
            }
            if (modeHud)
            {
                VerifyModeHud(player, light, suite.Contains("-english-"));
                ReportLine("DONE failures=" + failures);
                sceneTree.Quit(failures == 0 ? 0 : 1);
                return;
            }
            if (suite.StartsWith("light-r3-trial"))
            {
                await CheckDanR3(player, suite.EndsWith("-yes"));
                ReportLine("DONE failures=" + failures);
                ((SceneTree)Engine.GetMainLoop()).Quit(failures == 0 ? 0 : 1);
                return;
            }
            if (suite.EndsWith("-r3-bancho", StringComparison.Ordinal))
            {
                await VerifyBanchoR3(player, suite);
                ReportLine("DONE failures=" + failures);
                ((SceneTree)Engine.GetMainLoop()).Quit(failures == 0 ? 0 : 1);
                return;
            }
            if (suite.StartsWith("light-entry-"))
            {
                await ProfileRoomEntry(player,suite);
                ReportLine("DONE failures=" + failures);
                ((SceneTree)Engine.GetMainLoop()).Quit(failures == 0 ? 0 : 1);
                return;
            }
            if (suite == "light-115-merchant")
            {
                await VerifyMerchant115(player);
                ReportLine("DONE failures=" + failures);
                ((SceneTree)Engine.GetMainLoop()).Quit(failures == 0 ? 0 : 1);
                return;
            }
            if (suite.StartsWith("wc-"))
            {
                await VerifyWhitecar(player, suite[3..]);
                ReportLine("DONE failures=" + failures);
                ((SceneTree)Engine.GetMainLoop()).Quit(failures == 0 ? 0 : 1);
                return;
            }
            if (twins)
            {
                await VerifyTwins(player, light);
                ReportLine("DONE failures=" + failures);
                ((SceneTree)Engine.GetMainLoop()).Quit(failures == 0 ? 0 : 1);
                return;
            }
            if (opening)
            {
                Check("Cached menu tip follows the current run",
                    menuHint!.GetFormattedText().Contains(light ? "600" : "150") ? 1 : 0, 1);
                await VerifyOpening(player, light, modifiers.Count > 0);
                ReportLine("DONE failures=" + failures);
                ((SceneTree)Engine.GetMainLoop()).Quit(failures == 0 ? 0 : 1);
                return;
            }

            CardModel? perfect = null;
            CardModel? zenith = null;
            CardModel? balanceBounty = null;
            CardModel? farewell = null;
            if (suite.StartsWith("light-r2-victory"))
            {
                perfect = player.RunState.CreateCard<PerfectMod>(player);
                zenith = player.RunState.CreateCard<BlueZenith>(player);
                farewell = player.RunState.CreateCard<SeeYouNextTime>(player);
                if (!suite.EndsWith("base")) CardCmd.Upgrade(perfect);
                CardCmd.Upgrade(farewell);
                await CardPileCmd.Add([perfect,zenith,farewell], PileType.Deck);
            }
            if (suite == "victory")
            {
                perfect = player.RunState.CreateCard<PerfectMod>(player);
                zenith = player.RunState.CreateCard<BlueZenith>(player);
                await CardPileCmd.Add([perfect, zenith], PileType.Deck);
            }
            if (suite.EndsWith("-balance", StringComparison.Ordinal) || suite.EndsWith("-delete-bounty", StringComparison.Ordinal))
            {
                balanceBounty = player.RunState.CreateCard<MapBounty>(player);
                await CardPileCmd.Add(balanceBounty, PileType.Deck);
            }
            if (suite.StartsWith("light-relic29-pitting", StringComparison.Ordinal))
            {
                await VerifyPitting29(player,suite);
                ReportLine("DONE failures="+failures);
                ((SceneTree)Engine.GetMainLoop()).Quit(failures==0?0:1);
                return;
            }
            await RunManager.Instance.EnterRoomDebug(RoomType.Monster, MapPointType.Monster,
                ModelDb.Encounter<BowlbugsWeak>().ToMutable(), false);
            await WaitFor(() => CombatManager.Instance.IsInProgress && player.PlayerCombatState?.Hand.Cards.Count > 0, "Combat start");
            var choices = new Choices();
            using var scope = RunManager.Instance.CardSelectorStack.UseSelector(player, choices);
            var fixture = new CombatCheck(player, choices);
            if (suite.Contains("-148-")) await fixture.Verify148(suite,light);
            else if (suite.StartsWith("light-r2-victory"))
                await fixture.CheckVictoryR2(suite,perfect!,zenith!,farewell!);
            else if (suite.Contains("-pp-experience-")) await fixture.VerifyPpExperience(suite, light);
            else if (suite.Contains("-r3-gifts-")) await fixture.VerifyR3Gifts(suite);
            else if (suite.Contains("-r3-potions")) await fixture.VerifyR3Potions(suite, light);
            else if (suite.Contains("-relic29-")) await fixture.VerifyRelic29(suite);
            else if (suite == "light-music-mixed-host") await fixture.VerifyMixedMusicUi29();
            else if (suite == "light-music-prefs-persistence") fixture.VerifyLightMusicPersistence();
            else if (suite.Contains("-music-")) await fixture.VerifyMusic(suite,light);
            else if (suite.Contains("-hotfix-cards")) await fixture.VerifyHotfixCards(light);
            else if (suite=="light-chart-pair") await fixture.VerifyChartPair();
            else if (suite.Contains("-charts-"))
                await fixture.VerifyCharts(suite,light);
            else if (suite.EndsWith("-score-turns", StringComparison.Ordinal))
                await fixture.VerifyScoreTurns(light);
            else if (suite.EndsWith("-grip-tape", StringComparison.Ordinal))
                await fixture.VerifyGripTape(light);
            else if (suite.EndsWith("-common-expansion", StringComparison.Ordinal))
                await fixture.VerifyCommonExpansion(light);
            else if (suite.EndsWith("-uncommon-expansion", StringComparison.Ordinal))
                await fixture.VerifyUncommonExpansion(light);
            else if (suite.EndsWith("-115-damage"))
                await fixture.VerifyDamagePreview115(light);
            else if (suite.EndsWith("-december-cards"))
                await fixture.VerifyDecemberCards(light);
            else if (suite == "victory")
                await fixture.VerifyVictory(perfect!, zenith!);
            else if (suite.EndsWith("-native-feedback", StringComparison.Ordinal))
                await VerifyNativeFeedback(player, light);
            else if (suite.EndsWith("-ooparts", StringComparison.Ordinal))
                await VerifyOoparts(player, suite);
            else if (suite == "easy-stream")
                await fixture.VerifyEasyAndStream();
            else if (suite.EndsWith("-delete-bounty",StringComparison.Ordinal))
                await fixture.VerifyBountyRepeat(balanceBounty!,light);
            else if (suite.EndsWith("-balance",StringComparison.Ordinal))
                await fixture.VerifyBalance(light, suite.Contains("english"), balanceBounty!);
            else if (suite == "light")
                await fixture.VerifyLight();
            else if (suite == "light-rules")
                await fixture.VerifyLightRules();
            else if (suite == "light-catalog")
                fixture.VerifyLightCatalog();
            else if (suite == "tempo")
                await fixture.VerifyTempo();
            else
                await fixture.VerifyCombat();
            ReportLine("DONE failures=" + failures);
        }
        catch (Exception error)
        {
            ReportLine(error.ToString());
            failures++;
        }
        ((SceneTree)Engine.GetMainLoop()).Quit(failures == 0 ? 0 : 1);
    }

    private sealed class Choices : ICardSelector
    {
        internal CardModel? Preferred;
        internal readonly Queue<CardModel> Ordered = new();
        internal int? Count;
        internal int Requests { get; private set; }
        internal int LastPool, LastLimit, LastMin;
        internal bool CancelNext;
        public Task<IEnumerable<CardModel>> GetSelectedCards(IEnumerable<CardModel> cards, int min, int max)
        {
            Requests++;
            var available = cards.ToArray();
            LastPool=available.Length;LastLimit=max;LastMin=min;
            if (CancelNext)
            {
                CancelNext = false;
                return Task.FromResult<IEnumerable<CardModel>>([]);
            }
            if (Ordered.TryPeek(out var first) && available.Contains(first))
                return Task.FromResult<IEnumerable<CardModel>>([Ordered.Dequeue()]);
            if (Preferred is { } wanted && available.Contains(wanted))
            {
                Preferred = null;
                return Task.FromResult<IEnumerable<CardModel>>([wanted]);
            }
            return Task.FromResult(available.Take(Math.Clamp(Count ?? min, min, max)));
        }

        public CardRewardSelection GetSelectedCardReward(IReadOnlyList<CardCreationResult> cards,
            IReadOnlyList<CardRewardAlternative> alternatives) => throw new InvalidOperationException("Unexpected reward card choice");
    }

    private sealed partial class CombatCheck(Player player, Choices choices)
    {
        private readonly BlockingPlayerChoiceContext _context = new();
        private Creature Owner => player.Creature;
        private ICombatState Combat => Owner.CombatState!;
        private PlayerCombatState State => player.PlayerCombatState!;
        private Creature Enemy => Combat.HittableEnemies.First();
        private int Bpm => Owner.GetPowerAmount<BpmPower>();
        private int ComboAmount => Owner.GetPower<ComboPower>()!.DisplayAmount;

        private int CardPp()
        {
            var type = typeof(PippiCharacter).Assembly.GetType("Pippi.PippiCode.Character.PippiFight")!;
            var fight = AccessTools.Method(type, "For").Invoke(null, [Owner]);
            return (int)AccessTools.Field(type, "_cardPp").GetValue(fight)!;
        }

        private static int Plays(CardModel card) => CombatManager.Instance.History.CardPlaysStarted.Count(entry => entry.CardPlay.Card == card);

        private async Task<CardModel> Add<T>(PileType pile = PileType.Hand, bool upgrade = false) where T : CardModel
        {
            var card = Combat.CreateCard<T>(player);
            if (upgrade)
                CardCmd.Upgrade(card);
            var added = await CardPileCmd.AddGeneratedCardToCombat(card, pile, player);
            if (!added.success || card.Pile?.Type != pile)
                throw new InvalidOperationException("Could not place " + card.Id + " in " + pile);
            return card;
        }

        private async Task<CardModel> Play<T>(bool upgrade = false, int extra = 0) where T : CardModel
        {
            var card = await Add<T>(upgrade: upgrade);
            await Play(card, extra);
            return card;
        }

        private async Task Play(CardModel card, int extra = 0)
        {
            card.BaseReplayCount = extra;
            await CardCmd.AutoPlay(_context, card, card.TargetType == TargetType.AnyEnemy ? Enemy : null);
            if (Plays(card) == 0)
                throw new InvalidOperationException("Did not play " + card.Id);
        }

        private async Task EmptyHand()
        {
            foreach (var card in State.Hand.Cards.ToArray())
                await CardPileCmd.Add(card, PileType.Discard);
        }

        internal async Task VerifyEasyAndStream()
        {
            bool hasEzTip = ModelDb.Card<EasyMod>().HoverTips.OfType<HoverTip>().Any(tip =>
                tip.Title == "EZ" && tip.Description.Contains("18", StringComparison.Ordinal));
            Check("Easy shows the EZ explanation in the card catalog",
                hasEzTip ? 1 : 0, 1);

            await PowerCmd.Remove<StrengthPower>(Owner);
            await PowerCmd.Remove<WeakPower>(Owner);
            await EmptyHand();
            foreach (var enemy in Combat.HittableEnemies.ToArray())
            {
                await CreatureCmd.GainMaxHp(enemy, 1000);
                await PowerCmd.Remove<VulnerablePower>(enemy);
                await PowerCmd.Remove<ImbalancedPower>(enemy);
                await CreatureCmd.LoseBlock(_context, enemy, enemy.Block, null);
            }
            var fightType = typeof(PippiCharacter).Assembly.GetType("Pippi.PippiCode.Character.PippiFight")!;
            var fight = AccessTools.Method(fightType, "For").Invoke(null, [Owner]);
            AccessTools.Property(fightType, "Combo").SetValue(fight, 0);

            var target = Enemy;
            int health = target.CurrentHp;
            int combo = ComboAmount;
            var normal = await Play<Stream>();
            Check("Stream base damage per hit", normal.DynamicVars.Damage.IntValue, 4);
            Check("Stream hits five times even at zero Combo", health - target.CurrentHp, 20);
            Check("Only the normal contact reward for five hits", ComboAmount - combo, 5 * 20);

            health = target.CurrentHp;
            combo = ComboAmount;
            var upgraded = await Play<Stream>(upgrade: true);
            Check("Stream+ holds base damage at four", upgraded.DynamicVars.Damage.IntValue, 4);
            Check("Stream+ hits six times", health - target.CurrentHp, 24);
            Check("Six contact rewards on Stream+", ComboAmount - combo, 6 * 20);
            Check("Stream+ renders the new card description",
                upgraded.GetDescriptionForPile(PileType.Hand, target).Contains('{') ? 0 : 1, 1);

            await CreatureCmd.GainBlock(target, 100, ValueProp.Unpowered, null);
            health = target.CurrentHp;
            combo = ComboAmount;
            await Play<Stream>();
            Check("Fully blocked hits leave health unchanged", target.CurrentHp, health);
            Check("Damage against Block still earns Combo", ComboAmount - combo, 5 * 20);

            await CreatureCmd.LoseBlock(_context, target, target.Block, null);
            combo = ComboAmount;
            await Play<Stream>(extra: 1);
            Check("Replay earns Combo for both resolutions", ComboAmount - combo, 2 * 5 * 20);

            await CreatureCmd.SetCurrentHp(target, 1);
            combo = ComboAmount;
            await Play<Stream>();
            Check("Killing hit earns Combo once", ComboAmount - combo, 20);
        }

        internal async Task VerifyTempo()
        {
            await WaitFor(() => State.Phase == PlayerTurnPhase.Play, "First play phase");
            await EmptyHand();
            Task SetBpm(int amount) => PowerCmd.ModifyAmount(_context, Owner.GetPower<BpmPower>()!, amount - Bpm, Owner, null);
            void SetEnergy(int amount)
            {
                State.LoseEnergy(State.Energy);
                State.GainEnergy(amount);
            }
            int Drawn() => CombatManager.Instance.History.Entries.OfType<CardDrawnEntry>().Count(e => e.Card.Owner == player);
            Check("Starting BPM", Bpm, 150);
            Check("Starting Combo", ComboAmount, 30);
            Check("No hidden starting Dexterity", Owner.GetPowerAmount<DexterityPower>(), 0);
            await SetBpm(1000);
            Check("No automatic Strength", Owner.GetPowerAmount<StrengthPower>(), 0);
            Check("No automatic Dexterity", Owner.GetPowerAmount<DexterityPower>(), 0);
            var two = await Add<HalfTimeMod>();
            SetEnergy(1);
            Check("1000 BPM preserves a two-energy price", two.EnergyCost.GetWithModifiers(CostModifiers.All), 2);
            await SetBpm(199);
            Check("199 cannot cover one Energy", two.CanPlay() ? 1 : 0, 0);
            await SetBpm(200);
            for (int i=0;i<3;i++) Check("Repeat affordability "+i, two.CanPlay() ? 1 : 0, 1);
            Check("No preview spending", Bpm, 200);
            string Tip(PowerModel power) => power.HoverTips.OfType<HoverTip>().First().Description;
            var credit = Tip(Owner.GetPower<BpmPower>()!);
            Check("BPM tooltip resolves usable Energy", !credit.Contains('{') && credit.Contains("[blue]1[/blue]") ? 1 : 0,1);
            var progress=Tip(Owner.GetPower<ComboPower>()!);
            Check("Combo tooltip counts the starter's 30", !progress.Contains('{') && progress.Contains("70") ? 1 : 0,1);
            await ManualBalance(two);
            Check("Pays real Energy first", State.Energy, 0);
            Check("Only the missing Energy costs 50 BPM", Bpm, 150);
            two = await Add<HalfTimeMod>();
            await SetBpm(249);
            Check("249 cannot cover two", two.CanPlay() ? 1 : 0, 0);
            await SetBpm(250);
            await ManualBalance(two);
            Check("Pays multiple missing Energy exactly", Bpm, 150);
            await SetBpm(200);
            await ManualBalance(await Add<DefendPippi>());
            Check("Payment precedes the Skill bonus", Bpm, 160);
            await SetBpm(300);
            await ManualBalance(await Add<PenLift>());
            Check("Free Skill only gives BPM", Bpm, 310);
            await Play<DefendPippi>(extra:1);
            Check("Automatic and replayed Skills pay nothing", Bpm, 330);
            Check("No bonus draw at 300 BPM", (await CardPileCmd.Draw(_context,1,player)).Count(), 1);
            var x = await Add<MegaCrit.Sts2.Core.Models.Cards.Whirlwind>();
            Check("X ignores reserve at zero", x.EnergyCost.GetAmountToSpend(), 0);
            SetEnergy(2);
            Check("X sees only actual energy", x.EnergyCost.GetAmountToSpend(), 2);
            await EmptyHand();
            int before = Drawn();
            await Play<FingerSwitch>();
            Check("Five contacts after a Skill", ComboAmount, 130);
            Check("One draw for 100 gained", Drawn()-before, 1);
            await EmptyHand();
            foreach (var mob in Combat.HittableEnemies.ToArray())
            {
                await CreatureCmd.GainMaxHp(mob, 3000);
                await CreatureCmd.Heal(mob, 3000);
            }
            int energy = State.Energy, block = Owner.Block;
            int maxEnergy = (int)Hook.ModifyMaxEnergy(Combat, player, player.MaxEnergy);
            var gainCombo = AccessTools.Method(typeof(ComboPower), "GainCombo");
            before = Drawn();
            await (Task)gainCombo.Invoke(Owner.GetPower<ComboPower>(), [_context, 270, null])!;
            Check("Remainder + bulk gain draws three", Drawn()-before,3);
            await (Task)gainCombo.Invoke(Owner.GetPower<ComboPower>(), [_context, 600, null])!;
            Check("Unlock FC", Owner.GetPowerAmount<FullComboPower>(), 1);
            Check("No FC block", Owner.Block, block);
            Check("No Combo energy award", State.Energy, energy);
            Check("No FC energy cap", (int)Hook.ModifyMaxEnergy(Combat, player, player.MaxEnergy), maxEnergy);
            decimal normal = Owner.GetPower<ComboPower>()!.ModifyDamageMultiplicative(Enemy, 10, ValueProp.Unpowered, Owner, null, null);
            decimal fc = Owner.GetPower<FullComboPower>()!.ModifyDamageMultiplicative(Enemy, 10, ValueProp.Unpowered, Owner, null, null);
            Check("Exactly triple damage", (int)(10 * normal * fc), 30);
            await EmptyHand();
            await PowerCmd.Apply<FreedomDivePower>(_context,Owner,1,Owner,null);
            await SetBpm(271);
            SetEnergy(0);
            var shield=await Add<DefendPippi>();
            Check("Protected 222 cannot fund a partial payment",shield.CanPlay()?1:0,0);
            await SetBpm(272);
            await ManualBalance(shield);
            Check("Reserve honors 222 floor + Skill gain", Bpm,232);
            await SetBpm(350);
            var flash = await Add<FlashlightMod>();
            Check("Do not double spend printed cost and reserve",flash.CanPlay()?1:0,0);
            await SetBpm(472);
            Check("Enough for printed cost and reserve",flash.CanPlay()?1:0,1);
            await AdvanceBalance();
            Check("Reserve carries to next turn",Bpm,472);
            Check("FC leaves refill alone",State.Energy,maxEnergy);
        }

        internal async Task VerifyCombat()
        {
            foreach (var enemy in Combat.HittableEnemies.ToArray())
                await CreatureCmd.GainMaxHp(enemy, 10000);

            Check("osu pink map drawing", player.Character.MapDrawingColor.ToHtml(false) == "ff66aa" ? 1 : 0, 1);
            Check("osu pink remote target", player.Character.RemoteTargetingLineColor.ToHtml(false) == "ff66aa" ? 1 : 0, 1);
            VerifyDescriptions();

            int before = Bpm;
            var speed = await Play<HandSpeed>(extra: 1);
            Check("Hand Speed replay indices", Plays(speed), 2);
            Check("Hand Speed replay includes both Skill gains", Bpm - before, 100);
            before = ComboAmount;
            var combo = await Play<Combo>(upgrade: true, extra: 1);
            Check("Combo+ replay indices", Plays(combo), 2);
            Check("Combo+ replay counts each contact once", ComboAmount - before, 2 * 4 * 20);
            await Play<StrikePippi>();
            await EmptyHand();

            int energy = State.Energy;
            Check("Offering is played at 200+ Combo", ComboAmount >= 200 ? 1 : 0, 1);
            var offering = await Play<MegaCrit.Sts2.Core.Models.Cards.Offering>(extra: 1);
            Check("Offering gains only its replayed Energy",
                State.Energy - energy, 2 * offering.DynamicVars.Energy.IntValue);
            await EmptyHand();
            foreach (var pile in new[] { PileType.Draw, PileType.Discard, PileType.Exhaust })
            {
                var wanted = await Add<StrikePippi>(pile);
                choices.Preferred = wanted;
                await Play<EzPower>();
                Check("EZ retrieves exact card from " + pile, wanted.Pile?.Type == PileType.Hand ? 1 : 0, 1);
                await EmptyHand();
            }

            await Play<CommunityRhythmGame>();
            var picked = State.Hand.Cards.Single();
            Check("Community picks rare Power", picked.Type == CardType.Power && picked.Rarity == CardRarity.Rare ? 1 : 0, 1);
            Check("Community fixed combat cost", picked.EnergyCost.GetWithModifiers(CostModifiers.Local), 0);
            Check("Community adds for later play", Plays(picked), 0);
            await EmptyHand();

            await Play<BpFifty>();
            await Play<BpFifty>(upgrade: true);
            var toExhaust = await Add<StrikePippi>();
            before = CardPp();
            await CardCmd.Exhaust(_context, toExhaust);
            Check("Bp50 stacked on real exhaust", CardPp() - before, 13);
            await PowerCmd.Remove<BpFiftyPower>(Owner);
            await EmptyHand();

            await Play<SlashAlt>();
            before = Bpm;
            var amount = Math.Min(20, 1000 - before);
            await PowerCmd.Apply<BpmPower>(_context, Owner, 10, Owner, null);
            Check("SlashAlt doubles initial small gain", Bpm - before, amount);
            await PowerCmd.Remove<SlashAltPower>(Owner);

            await Play<CycleHit>(upgrade: true);
            var mark = Enemy.GetPower<CycleHitPower>()!;
            Check("Cycle Hit duration", mark.Amount, 3);
            Check("Cycle Hit+ probability", mark.DynamicVars["Chance"].IntValue, 75);
            // Force the probability only in this check to verify independent, native multi-hit retargeting.
            mark.DynamicVars["Chance"].BaseValue = 100;
            var other = Combat.HittableEnemies.Last();
            int hp = Owner.CurrentHp;
            int enemyHp = other.CurrentHp;
            await DamageCmd.Attack(3).FromMonster(Enemy.Monster!).WithHitCount(3)
                .OnlyPlayAnimOnce().Execute(_context);
            Check("Cycle Hit protects original target on redirected hits", Owner.CurrentHp, hp);
            Check("Cycle Hit redirects all three segments in this check", enemyHp - other.CurrentHp, 9);
            await PowerCmd.Remove(mark);

            await Play<ComboBreak>();
            await CreatureCmd.LoseBlock(_context, Owner, Owner.Block, null);
            await EmptyHand();
            var nextCombo = ComboAmount;
            await DamageCmd.Attack(1).FromMonster(Enemy.Monster!).Execute(_context);
            Check("Damage does not drain normal Combo", ComboAmount, nextCombo);
            await Play<ScorePush>();
            Check("Combo Break pays Block for manual Combo costs", Owner.Block, 15);
            Check("Paid Combo remains spent", ComboAmount, nextCombo-50);
            await EmptyHand();

            await Play<HiddenMod>();
            Check("Hidden provides native Nemesis", Owner.GetPowerAmount<NemesisPower>(), 1);
            Check("Hidden grants immediate Intangible", Owner.GetPowerAmount<IntangiblePower>(), 1);
            await PowerCmd.Remove<IntangiblePower>(Owner);
            await PowerCmd.Remove<NemesisPower>(Owner);
            await Play<RestSlider>(upgrade: true);
            Check("Rest Slider+ Buffer", Owner.GetPowerAmount<BufferPower>(), 4);
            await EmptyHand();

            var front = await Add<StrikePippi>();
            var middle = await Add<DefendPippi>();
            var third = await Add<StrikePippi>();
            var fourth = await Add<DefendPippi>();
            await Play<RelaxMod>();
            Check("Relax plays first three hand cards", Plays(front) + Plays(middle) + Plays(third), 3);
            Check("Relax leaves fourth card", Plays(fourth), 0);
            await EmptyHand();

            await PowerCmd.Remove<BufferPower>(Owner);
            await CreatureCmd.LoseBlock(_context, Owner, Owner.Block, null);
            await Play<HalfTimeMod>(upgrade: true);
            int hpBeforeHalfTime = Owner.CurrentHp;
            await DamageCmd.Attack(17).FromMonster(Enemy.Monster!).Execute(_context);
            Check("Half Time+ reduces incoming damage by 12", hpBeforeHalfTime - Owner.CurrentHp, 5);
            await PowerCmd.Remove<HalfTimeModPower>(Owner);
            await Play<EasyMod>();
            await DamageCmd.Attack(Owner.MaxHp + 40).FromMonster(Enemy.Monster!).Execute(_context);
            Check("EZ revives to full HP", Owner.CurrentHp, Owner.MaxHp);
            Check("EZ spends one charge on death", Owner.GetPowerAmount<EasyModPower>(), 1);

            await Play<GalaxyCollapse>(extra: 1);
            var inHand = await Add<StrikePippi>();
            await Play<HarumachiClover>(upgrade: true);
            Check("Clover grants Replay 2", inHand.BaseReplayCount, 2);
            var later = await Add<StrikePippi>();
            Check("Clover does not affect later cards", later.BaseReplayCount, 0);
            Check("Clover death timer", Owner.GetPowerAmount<HarumachiCloverPower>(), 4);
            Check("Galaxy Collapse stacks", Owner.GetPowerAmount<GalaxyCollapsePower>(), 2);
            Check("Galaxy Collapse raises hand cap", Owner.GetPower<GalaxyCollapsePower>()!.ModifyMaxHandSizeLate(player, 10), 16);
            int turn = State.TurnNumber;
            PlayerCmd.EndTurn(player, canBackOut: false);
            await WaitFor(() => State.TurnNumber > turn && State.Phase == PlayerTurnPhase.Play, "Turn two draw");
            Check("Only Galaxy grants turn energy", State.Energy, State.MaxEnergy + 2);
            Check("Galaxy still draws two extra cards", State.Hand.Cards.Count >= 7 ? 1 : 0, 1);
            await EmptyHand();

            Owner.GetPower<BpmPower>()!.SetAmount(150);
            var locked = await Add<PerfectMod>();
            var xCost = await Add<MegaCrit.Sts2.Core.Models.Cards.Whirlwind>();
            await Play<PpRework>(upgrade: true);
            Check("pp rework includes the whole hand", locked.EnergyCost.GetWithModifiers(CostModifiers.Local) is >= 0 and <= 2 ? 1 : 0, 1);
            Check("pp rework rolls X to a payable number", xCost.EnergyCost.GetAmountToSpend() is >= 0 and <= 2 ? 1 : 0, 1);
            await PowerCmd.Remove<PpReworkPower>(Owner);
            await EmptyHand();

            var drawn = await Add<StrikePippi>(PileType.Draw);
            await CardPileCmd.Add(drawn, PileType.Draw, CardPilePosition.Top);
            await Play<HardRockMod>(upgrade: true);
            Check("Hard Rock+ plays the drawn Attack twice", Plays(drawn), 2);
            await EmptyHand();

            var targets = new List<CardModel>();
            foreach (var pile in new[] { PileType.Hand, PileType.Draw, PileType.Discard, PileType.Exhaust })
                targets.Add(await Add<StrikePippi>(pile));
            var counts = targets.Select(Plays).ToArray();
            var nested = await Add<AutoMod>();
            await Play<AutoMod>();
            for (int i = 0; i < targets.Count; i++)
                Check("Auto plays pile card " + i + " once", Plays(targets[i]) - counts[i], 1);
            Check("Nested Auto makes finite progress", Plays(nested), 1);
        }

        private void VerifyDescriptions()
        {
            CardModel[] samples = [
                Combat.CreateCard<HiddenMod>(player), Combat.CreateCard<SlashAlt>(player),
                Combat.CreateCard<Stack>(player), Combat.CreateCard<GalaxyCollapse>(player),
                Combat.CreateCard<DaidaiGenome>(player), Combat.CreateCard<PpRework>(player),
                Combat.CreateCard<BlueZenith>(player), Combat.CreateCard<StreamAttack>(player),
                Combat.CreateCard<MapBounty>(player), Combat.CreateCard<Supporter>(player)
            ];
            foreach (var card in samples)
            {
                string text = card.GetDescriptionForPile(PileType.Hand, Enemy);
                CardCmd.Upgrade(card);
                string upgraded = card.GetDescriptionForPile(PileType.Hand, Enemy);
                Check("Formats both descriptions for " + card.Id, text.Length > 0 && upgraded.Length > 0 &&
                    !text.Contains('{') && !upgraded.Contains('{') ? 1 : 0, 1);
            }
        }

        internal async Task VerifyVictory(CardModel perfectSource, CardModel zenithSource)
        {
            var all = new[] { PileType.Hand, PileType.Draw, PileType.Discard, PileType.Exhaust };
            var zenith = CardPile.GetCards(player, all).OfType<BlueZenith>().Single();
            int count = player.Deck.Cards.Count;
            SetReviewedCombo(1001);
            Check("Blue Zenith costs zero", zenith.EnergyCost.GetWithModifiers(CostModifiers.All), 0);
            await Play(zenith);
            Check("Blue Zenith purges persistent original", player.Deck.Cards.Contains(zenithSource) ? 1 : 0, 0);
            var perfect = CardPile.GetCards(player, all).OfType<PerfectMod>().Single();
            await Play(perfect, extra: 1);
            Check("Perfect replay shares one victory reward", Owner.GetPowerAmount<PerfectModPower>(), 1);
            await EmptyHand();
            await Play<HiddenMod>();
            await Play<Supporter>();
            await Play<Supporter>(upgrade: true);
            await Play<Composure>(extra: 1);
            Check("Composure replay reserves one PP payout", CardPp(), 150);

            var enemies = Combat.HittableEnemies.ToArray();
            await CreatureCmd.SetCurrentHp(enemies[0], 1);
            int upgraded = player.Deck.Cards.Count(c => c.IsUpgraded);
            await Play<DaidaiGenome>();
            Check("Daidai lethal immediately upgrades permanent deck", player.Deck.Cards.Count(c => c.IsUpgraded) - upgraded, 1);
            foreach (var extra in Combat.HittableEnemies.Skip(1).ToArray())
                await CreatureCmd.Kill(extra);
            count = player.Deck.Cards.Count;
            var room = (CombatRoom)player.RunState.CurrentRoom!;
            var final = Enemy;
            await CreatureCmd.LoseBlock(_context, final, final.Block, null);
            await CreatureCmd.SetMaxHp(final, 9000);
            await CreatureCmd.Heal(final, 9000);
            await Play<MapBounty>(upgrade: true);
            await CreatureCmd.SetCurrentHp(final, 1);
            var history = player.RunState.CurrentMapPointHistoryEntry!.GetEntry(player.NetId);
            int before = history.UpgradedCards.Count;
            var finisher = await Add<DaidaiGenome>();
            if (!finisher.TryManualPlay(final))
                throw new InvalidOperationException("Could not enqueue the winning attack");
            await WaitFor(() => room.ExtraRewards.ContainsKey(player) && player.Deck.Cards.Count <= count - 3, "Victory rewards and Perfect removal");
            var reward = room.ExtraRewards[player].First(x => x.GetType().Name == "PpCombatReward").ToSerializable();
            Check("Winning Daidai hit records one permanent upgrade", history.UpgradedCards.Count - before, 1);
            Check("SSH grade at combat victory", reward.OptionCount, 6);
            Check("Victory PP includes Bounty and Zenith before Supporter multipliers", reward.GoldAmount, (int)((150 + 150 + 100 + 7) * 1.2m * 1.3m));
            Check("Perfect removes two choices plus itself", count - player.Deck.Cards.Count, 3);
            Check("Perfect removes the triggering deck card", player.Deck.Cards.Contains(perfectSource) ? 1 : 0, 0);
        }
    }
}
