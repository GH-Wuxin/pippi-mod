using MegaCrit.Sts2.Core.Models.Encounters;
using MegaCrit.Sts2.Core.Models.Powers;
using Pippi.PippiCode.Powers;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using MegaCrit.Sts2.Core.ValueProps;
using HarmonyLib;
using Godot;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Nodes.Screens;
using MegaCrit.Sts2.Core.Nodes.Screens.Overlays;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Map;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;
using Pippi.PippiCode.Cards;
using Pippi.PippiCode.Monsters;
using Pippi.PippiCode.Progression.Events;

public static partial class ReplayCheck
{
    private static async Task VerifyEventRework(Player player, string suite, bool ranked)
    {
        var manager = RunManager.Instance;
        var run = manager.DebugOnlyGetState()!;
        void Yes(string name, bool condition) => Check(name, condition ? 1 : 0, 1);
        async Task<T> Open<T>() where T : RoomEvent
        {
            var ev = (T)ModelDb.Event<T>().ToMutable();
            await ev.BeginEvent(player, null, false);
            ReportLine(ev.Id + " " + ev.InitialDescription.GetFormattedText());
            foreach (var option in ev.CurrentOptions)
                ReportLine("  " + option.TextKey + " " + option.Description.GetFormattedText());
            return ev;
        }
        async Task Choose(RoomEvent ev, string key) =>
            await ev.CurrentOptions.Single(o => o.TextKey.EndsWith("." + key)).Chosen();

        if (suite.EndsWith("-trial"))
        {
            await manager.EnterAct(1, false);
            await manager.EnterMapCoordDebug(run.Map.StartingMapPoint.coord, RoomType.RestSite);
            var initial = player.Relics.ToArray();
            var loan = await Open<Qualified>();
            var selecting = Choose(loan, "TRIAL");
            await WaitFor(() => NOverlayStack.Instance?.Peek() is NChooseARelicSelection, "Qualified offers");
            var screen = (NChooseARelicSelection)NOverlayStack.Instance!.Peek()!;
            var row = screen.GetNode<Control>("RelicRow");
            Check("two trial offers", row.GetChildCount(), 2);
            screen.Call("SelectHolder", row.GetChild(0));
            await selecting;
            var temporary = player.Relics.Except(initial).Single();
            Yes("no collateral", initial.All(r => player.Relics.Contains(r)));
            var stateType = ModType("Progression.Events.RoomEventProgress");
            var data = AccessTools.Method(stateType, "Get").Invoke(null, [player])!;
            object? ActiveLoan() => data.GetType().GetProperty("Loan")!.GetValue(data);
            int Left() => (int)ActiveLoan()!.GetType().GetProperty("Remaining")!.GetValue(ActiveLoan())!;
            Check("starts at three", Left(), 3);
            var settle = AccessTools.Method(typeof(Qualified), "AfterBattle");
            for (int i=2; i>=1; --i)
            {
                await (Task)settle.Invoke(null, [player, false])!;
                Check("failed trial", Left(), i);
                Yes("still held", player.Relics.Contains(temporary));
            }
            bool perfect = !suite.Contains("-return-");
            await (Task)settle.Invoke(null, [player, perfect])!;
            Yes("loan cleared", ActiveLoan() == null);
            Yes("third result", player.Relics.Contains(temporary) == perfect);
            return;
        }

        if (suite.EndsWith("-trade"))
        {
            await manager.EnterMapCoordDebug(run.Map.StartingMapPoint.coord, RoomType.RestSite);
            var points = Enumerable.Range(0, run.Map.GetRowCount()).SelectMany(run.Map.GetPointsInRow)
                .Where(p => p.coord.row > 0).OrderBy(p => p.coord.row).ThenBy(p => p.coord.col).ToList();
            foreach (var node in points) node.PointType = MapPointType.Unknown;
            var ev = await Open<PreviewTrack>();
            AccessTools.Method(GradeWallet, "Refund").Invoke(null, [player, 33]);
            int wallet = LightPpBalance(player);
            int coins = player.Gold;
            await Choose(ev, "ALL");
            var map = ModType("Progression.Events.RoomEventMap");
            object? At(MapPoint p) => AccessTools.Method(map, "Find").Invoke(null, [run, p.coord]);
            RoomType TypeOf(MapPoint p) => (RoomType)At(p)!.GetType().GetProperty("Type")!.GetValue(At(p))!;
            var first = points.First(x => At(x) != null);
            var firstType = TypeOf(first);
            var other = points.First(x => At(x) != null && TypeOf(x) != firstType);
            var secondType = TypeOf(other);
            await ev.CurrentOptions[0].Chosen();
            await ev.CurrentOptions[0].Chosen();
            Check("no payment before confirmation", player.Gold, coins);
            await Choose(ev, "BUY");
            Check("mixed pp", wallet - LightPpBalance(player), 33);
            Check("mixed gold", coins - player.Gold, 29);
            Yes("swapped room types", TypeOf(first) == secondType && TypeOf(other) == firstType);
            Yes("one exchange only", ev.IsFinished);
            return;
        }

        if (suite.EndsWith("-cards"))
        {
            await manager.EnterMapCoordDebug(run.Map.StartingMapPoint.coord, RoomType.RestSite);
            var pack = await Open<MapPack>();
            await Open<RecycleCards>();
            await Open<MapForMap>();
            var f2 = await Open<F2>();
            if (!ranked)
            {
                Yes("Loved F2 still takes gold", f2.CurrentOptions.Any(o => o.TextKey.EndsWith("NEXT_GOLD")));
                Yes("Loved retains original pack", pack.CurrentOptions.All(o => !o.TextKey.EndsWith("INSANE")));
                return;
            }
            int hp = player.Creature.CurrentHp;
            await Choose(f2, "NEXT");
            Check("F2 uncommon costs 5", hp - player.Creature.CurrentHp, 5);
            await Choose(f2, "NEXT");
            Check("F2 rare costs 10 more", hp - player.Creature.CurrentHp, 15);
            var before = player.Deck.Cards.ToArray();
            await Choose(f2, "TAKE");
            Yes("F2 rare", player.Deck.Cards.Except(before).Single().Rarity == CardRarity.Rare);
            foreach (var (key, c, u, r, w) in new[] { ("EASY", 7, 4, 1, 0), ("HARD", 4, 5, 2, 3), ("INSANE", 0, 3, 4, 6) })
            {
                var download = key == "EASY" ? pack : await Open<MapPack>();
                Check("pack options", download.CurrentOptions.Count, 4);
                before = player.Deck.Cards.ToArray();
                await Choose(download, key);
                var added = player.Deck.Cards.Except(before).ToArray();
                Check(key + " count", added.Length, c + u + r + w);
                Check(key + " common", added.OfType<BeatmapCard>().Count(x => x.Rarity == CardRarity.Common), c);
                Check(key + " uncommon", added.OfType<BeatmapCard>().Count(x => x.Rarity == CardRarity.Uncommon), u);
                Check(key + " rare", added.OfType<BeatmapCard>().Count(x => x.Rarity == CardRarity.Rare), r);
                Check(key + " WIP", added.OfType<Wip>().Count(), w);
            }
            var wip = player.Deck.Cards.OfType<Wip>().First();
            Yes("quest", wip.Type == CardType.Quest && wip.Keywords.Contains(CardKeyword.Unplayable) &&
                !wip.CanBeGeneratedInCombat && !wip.CanBeGeneratedByModifiers);
            var copy = run.CreateCard(ModelDb.Card<Wip>(), player);
            ReportLine("Quest before: " + wip.GetDescriptionForPile(PileType.Deck));
            CardCmd.Upgrade(copy);
            ReportLine("Quest preview: " + copy.GetDescriptionForPile(PileType.Deck));
            Yes("preview only", copy.IsUpgraded && player.Deck.Cards.Contains(wip));
            before = player.Deck.Cards.ToArray();
            CardCmd.Upgrade(wip);
            await WaitFor(() => !player.Deck.Cards.Contains(wip), "WIP replaced");
            Yes("fresh song", player.Deck.Cards.Except(before).Single() is BeatmapCard { IsUpgraded: false });
            return;
        }

        if (suite.EndsWith("-dt") || suite.EndsWith("-ht"))
        {
            await manager.EnterAct(1, false);
            await manager.EnterMapCoordDebug(run.Map.StartingMapPoint.coord, RoomType.RestSite);
            bool fast = suite.EndsWith("-dt");
            await Choose(await Open<RateChange>(), fast ? "DT" : "HT");
            RoomCounter counter = fast ? player.GetRelic<FastPractice>()! : player.GetRelic<SlowPractice>()!;
            Check("initial counter", counter.DisplayAmount, 3);
            var power = run.CreateCard<AiNoSukima>(player);
            await CardPileCmd.Add(power, PileType.Deck);
            var auto = await Open<AutoPlayRoom>();
            Yes("Auto accepts a power", !auto.CurrentOptions.First().IsLocked);
            var mod = ModelDb.Enchantment<AutoStart>().ToMutable();
            Yes("no attack enchant", !mod.CanEnchant(player.Deck.Cards.OfType<StrikePippi>().First()));
            CardCmd.Enchant(mod, power, 1);
            ReportLine("Auto " + power.GetDescriptionForPile(PileType.Deck));
            await manager.EnterRoomDebug(RoomType.Monster, MapPointType.Monster, ModelDb.Encounter<BowlbugsWeak>().ToMutable(), false);
            await WaitFor(() => player.PlayerCombatState?.Phase == PlayerTurnPhase.Play, "tempo combat");
            var pc = player.PlayerCombatState!;
            var me = player.Creature;
            var targets = me.CombatState!.Enemies.ToArray();
            foreach (var target in targets)
            {
                ReportLine("enemy " + target.Monster!.Id + " " + target.CurrentHp + "/" + target.MaxHp);
                Check("starting strength", target.GetPower<StrengthPower>()?.Amount ?? 0, fast ? 2 : -5);
                Check("tempo power", fast ? (target.GetPower<RitualPower>()?.Amount ?? 0) : (target.GetPower<WeakPower>()?.Amount ?? 0), fast ? 1 : 99);
            }
            Yes("auto power applied", me.HasPower<GapChordPower>());
            Check("no opening energy cost", pc.Energy, 3);
            await CreatureCmd.Kill(targets, force: true);
            await CombatManager.Instance.CheckWinCondition();
            await WaitFor(() => !CombatManager.Instance.IsInProgress && counter.DisplayAmount == 2, "after first win");
            var best = await Open<KeepHighScore>();
            Yes("personal best replay sees played original", best.CurrentOptions.Any(o => o.TextKey.EndsWith(".REPLAY") && !o.IsLocked));
            int balance = LightPpBalance(player);
            Yes("scored pp", balance > 0);
            await Choose(best, "CASH");
            Check("claim single fight again", LightPpBalance(player), balance * 2);
            return;
        }
        bool actTwo = suite.EndsWith("-cut") || suite.EndsWith("-ban");
        await manager.EnterAct(actTwo ? 1 : 2, false);
        await manager.EnterMapCoordDebug(run.Map.StartingMapPoint.coord, RoomType.RestSite);
        if (suite.EndsWith("-ban"))
        {
            await Open<RateChange>();
            await Open<Qualified>();
            var ban = await Open<BanOne>();
            Check("ban choices", ban.CurrentOptions.Count, 4);
            await ban.CurrentOptions[0].Chosen();
            Yes("ban finishes with no combat", ban.IsFinished && run.CurrentRoom is not CombatRoom);
            return;
        }
        bool wager = suite.EndsWith("-wager") || suite.EndsWith("-timed");
        if (!actTwo && !wager)
            run.Act.SetBossEncounter(suite.Split('-').Last() switch
            {
                "head" or "axe" => ModelDb.Encounter<QueenBoss>(),
                "claw" or "bash" or "bite" => ModelDb.Encounter<TestSubjectBoss>(),
                "eyes" or "ebb" => ModelDb.Encounter<AeonglassBoss>(),
                _ => ModelDb.Encounter<TaikoFinalFight>()
            });
        EventModel canonical = actTwo ? ModelDb.Event<CutVersion>() :
            wager ? ModelDb.Event<FcWager>() : ModelDb.Event<PracticeTail>();
        await manager.EnterRoomDebug(RoomType.Event, MapPointType.Unknown, canonical, false);
        await WaitFor(() => manager.EventSynchronizer.GetLocalEvent()?.CurrentOptions.Count > 0, "event choices");
        var room = manager.EventSynchronizer.GetLocalEvent()!;
        foreach (var opt in room.CurrentOptions) ReportLine(opt.TextKey + " " + opt.Description.GetFormattedText());
        if (!ranked)
        {
            Yes("Loved has no practice battle", room.CurrentOptions.All(o => !o.TextKey.EndsWith(".ROLL")));
            return;
        }
        string button = actTwo ? "SHORT" : wager ? suite.EndsWith("-timed") ? "S" : "BET" : suite.Split('-').Last().ToUpperInvariant();
        if (suite.Contains("-segments-"))
            HarmonyLib.AccessTools.Field(typeof(CutVersion), "_encounter").SetValue(room, ModelDb.Encounter<DecimillipedeElite>());
        int idx = room.CurrentOptions.ToList().FindIndex(o => o.TextKey.EndsWith("." + button));
        Check("has " + button, idx >= 0 ? 1 : 0, 1);
        int pp = LightPpBalance(player);
        bool block = suite.Contains("-guard-");
        if (block) await CreatureCmd.SetCurrentHp(player.Creature, player.Creature.MaxHp - 10);
        int previous = player.Creature.CurrentHp;
        int maxHp = player.Creature.MaxHp;
        int gold = player.Gold;
        manager.EventSynchronizer.ChooseLocalOption(idx);
        await manager.EventSynchronizer.AwaitPendingOptionTasks();
        if (button == "SKIP")
        {
            Yes("skip is free", room.IsFinished && previous == player.Creature.CurrentHp && run.CurrentRoom is EventRoom);
            return;
        }
        await WaitFor(() => run.CurrentRoom is CombatRoom && player.PlayerCombatState?.Phase == PlayerTurnPhase.Play, "event play phase");
        var battle = (CombatRoom)run.CurrentRoom!;
        ReportLine("ENEMIES " + string.Join(", ", battle.Enemies.Select(c => c.Monster!.Id + " " + c.Monster.NextMove.Id)));
        if (wager)
        {
            Yes("two full groups", battle.Encounter is WagerEncounter && battle.Enemies.Count() >= 2);
            Check("one encounter", battle.RoomType == RoomType.Elite ? 1 : 0, 1);
            Check("stake deducted", maxHp - player.Creature.MaxHp, button == "BET" ? 12 : 6);
            await CreatureCmd.Kill(battle.Enemies.Where(c => c.IsAlive).ToArray(), force: true);
            await CombatManager.Instance.CheckWinCondition();
            await WaitFor(() => !CombatManager.Instance.IsInProgress, "wager victory");
            Check("stake returned", player.Creature.MaxHp, maxHp);
            await manager.ProceedFromTerminalRewardsScreenAsync();
            await WaitFor(() => run.CurrentRoom is EventRoom, "back to wager");
            var rewardEvent = manager.EventSynchronizer.GetLocalEvent()!;
            Yes("choice after win", rewardEvent.CurrentOptions.Any(o => o.TextKey.EndsWith(".GIFT")));
            var progress = ModType("Progression.Events.RoomEventProgress");
            var data = HarmonyLib.AccessTools.Method(progress, "Get").Invoke(null, [player])!;
            var gifts = (IEnumerable<MegaCrit.Sts2.Core.Saves.Runs.SerializableRelic>)data.GetType().GetProperty("BattleChoices")!.GetValue(data)!;
            Check("unique gifts", gifts.Select(r => r.Id).Distinct().Count(), 3);
            foreach (var r in gifts) ReportLine("offered " + r.Id);
            await Choose((FcWager)rewardEvent, "SKIP");
            Yes("decline gifts", rewardEvent.IsFinished);
            return;
        }
        async Task End(int number)
        {
            PlayerCmd.EndTurn(player, canBackOut: false);
            await WaitFor(() => player.PlayerCombatState?.TurnNumber > number &&
                player.PlayerCombatState.Phase == PlayerTurnPhase.Play, "next player turn");
        }
        async Task Guard()
        {
            await CreatureCmd.GainBlock(player.Creature, 300, ValueProp.Unpowered, null, fast: true);
        }
        if (actTwo)
        {
            for (int turn = 1; turn <= 3; ++turn)
            {
                Yes("shared timer at turn " + turn, battle.Enemies.Where(c => c.IsAlive).All(c =>
                    c.GetPower<CutTimerPower>()?.Amount == 4 - turn));
                if (suite.Contains("-segments-") && (turn == 1 || turn == 3))
                {
                    var segment = battle.Enemies.First(c => c.IsAlive);
                    await CreatureCmd.Kill(segment);
                    Yes("segment down", !segment.IsAlive);
                }
                await Guard();
                if (turn < 3) await End(turn);
            }
            PlayerCmd.EndTurn(player, canBackOut: false);
            await WaitFor(() => !CombatManager.Instance.IsInProgress, "all three enemy turns and escape");
            Check("timeout gives no pp", LightPpBalance(player), pp);
            Check("timeout gives no gold", player.Gold, gold);
            Yes("no active enemies", !battle.Enemies.Any(c => c.IsAlive));
            return;
        }
        string move = button switch
        {
            "HEAD" => "OFF_WITH_YOUR_HEAD", "AXE" => "EXECUTION", "EYES" => "EYE_LASERS",
            "CLAW" => "MULTI_CLAW", "BASH" => "SKULL_BASH", _ => button
        } + "_MOVE";
        Yes("actual chosen intent", battle.Enemies.Any(c => c.Monster?.NextMove.Id == move));
        if (button == "CRUSH")
        {
            var taiko = battle.Enemies.Single().Monster!;
            int remaining = (int)AccessTools.PropertyGetter(typeof(Taikonator), "Durability").Invoke(taiko, null)!;
            Check("practice opening balloon", remaining, 114);
        }
        if (suite.Contains("-forms-"))
        {
            int kills = run.ExtraFields.TestSubjectKills;
            var subject = battle.Enemies.Single();
            await CreatureCmd.Kill(subject);
            Check("practice form gives no kill credit", run.ExtraFields.TestSubjectKills, kills);
            Yes("practice keeps the native transition", subject.IsDead);
            return;
        }
        if (block)
        {
            await Guard();
            var hand = player.PlayerCombatState!.Hand;
            var hit = battle.CombatState.CreateCard<StrikePippi>(player);
            await CardPileCmd.Add(hit, PileType.Hand);
            Yes("manual play", hit.TryManualPlay(battle.Enemies.First()));
            await WaitFor(() => !hand.Cards.Contains(hit) && hit.Pile?.Type != PileType.Play &&
                (button != "ROLL" || player.Creature.Block < 300), "attack resolves during practice");
        }
        PlayerCmd.EndTurn(player, canBackOut: false);
        await WaitFor(() => run.CurrentRoom is EventRoom && player.GetRelic<PracticeClip>() != null, "practice event resumes");
        Check("practice grants no pp", LightPpBalance(player), pp);
        Check("practice grants no gold", player.Gold, gold);
        if (block) Check("full block gets heal", player.Creature.CurrentHp, previous + 5);
        else Yes("real attack hurts", player.Creature.CurrentHp < previous);
        Check("one practice relic", player.Relics.OfType<PracticeClip>().Count(), 1);
        ReportLine("HP " + previous + " -> " + player.Creature.CurrentHp);
        if (button != "ROLL") return;
        await manager.EnterRoomDebug(RoomType.Boss, MapPointType.Boss, ModelDb.Encounter<TaikoFinalFight>().ToMutable(), false);
        await WaitFor(() => player.PlayerCombatState?.Phase == PlayerTurnPhase.Play, "real boss");
        var boss = player.Creature.CombatState!.Enemies.Single().Monster!;
        void Roll() => boss.SetMoveImmediate((MoveState)boss.MoveStateMachine!.States["ROLL_MOVE"], true);
        Roll();
        int start = player.Creature.CurrentHp;
        var opening = player.Creature.CombatState!.CreateCard<StrikePippi>(player);
        await CardPileCmd.Add(opening, PileType.Hand);
        Yes("play during real drumroll", opening.TryManualPlay(boss.Creature));
        await WaitFor(() => !player.PlayerCombatState!.Hand.Cards.Contains(opening) && opening.Pile?.Type != PileType.Play, "manual card during real roll");
        await End(1);
        Check("clip covers early and remaining hits", player.Creature.CurrentHp, start);
        Yes("first use spent", player.GetRelic<PracticeClip>()?.IsUsedUp != false);
        if (player.Creature.CurrentHp < 45)
            await CreatureCmd.SetCurrentHp(player.Creature, player.Creature.MaxHp);
        start = player.Creature.CurrentHp;
        Roll();
        await End(2);
        Yes("second roll inflicts damage", player.Creature.CurrentHp < start);
    }
}
