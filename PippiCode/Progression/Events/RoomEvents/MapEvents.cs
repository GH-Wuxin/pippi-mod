using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Gold;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.Events;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Map;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Screens.Map;
using MegaCrit.Sts2.Core.Odds;
using MegaCrit.Sts2.Core.Random;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Runs.History;

namespace Pippi.PippiCode.Progression.Events;

public sealed class PreviewTrack() : RoomEvent("PREVIEW", 1)
{
    private readonly record struct PointChoice(int Row, int Column, MapPoint Point);
    private List<PointChoice> _candidates = [];
    protected override bool HasRankedIntro => true;
    public override bool IsShared => true;

    public override bool IsAllowed(IRunState runState) =>
        base.IsAllowed(runState) && Available(runState).Any();

    protected override IReadOnlyList<EventOption> GenerateInitialOptions()
    {
        _candidates = Available(Player.RunState)
            .Select(p => new PointChoice(p.coord.row, p.coord.col, p)).ToList();
        if (_candidates.Count == 0)
            return [Leave()];
        if (!Light)
            return [Choice("SPREAD", Spread, tips: WithRules()), Choice("MONEY", Money)];
        return [Choice("ALL", RevealAll), Leave()];
    }

    private Task RevealAll()
    {
        foreach (var point in _candidates) RoomEventMap.Reveal(Player.RunState, point.Point);
        SelectPoint(null, 0);
        return Task.CompletedTask;
    }

    private PointChoice Nearest()
    {
        var current = Player.RunState.CurrentMapPoint;
        var reachable = new HashSet<MapPoint>();
        var queue = new Queue<MapPoint>();
        if (current != null) queue.Enqueue(current);
        while (queue.TryDequeue(out var point))
            if (reachable.Add(point))
                foreach (var child in point.Children) queue.Enqueue(child);
        return _candidates.OrderByDescending(c => reachable.Contains(c.Point)).ThenBy(c => c.Row)
            .ThenBy(c => Math.Abs(c.Column - (current?.coord.col ?? 0))).ThenBy(c => c.Column).First();
    }

    private Task Money()
    {
        var run = Player.RunState;
        if (Player == run.Players[0])
        {
            bool found = false;
            foreach (var candidate in _candidates)
            {
                var type = RoomEventMap.PreviewType(run, candidate.Point);
                if (type is not (RoomType.Shop or RoomType.Treasure)) continue;
                RoomEventMap.Reveal(run, candidate.Point, type, paysGold: true);
                found = true;
            }
            if (!found)
                RoomEventMap.Reveal(run, Nearest().Point, RoomType.Treasure, paysGold: true);
        }
        Finish("MONEY");
        return Task.CompletedTask;
    }

    internal static IEnumerable<MapPoint> Available(IRunState run)
    {
        for (int row = (run.CurrentMapCoord?.row ?? 0) + 1; row < run.Map.GetRowCount(); ++row)
            foreach (var point in run.Map.GetPointsInRow(row).Where(p => p.PointType == MapPointType.Unknown &&
                         RoomEventMap.Find(run, p.coord) == null).OrderBy(p => p.coord.col))
                yield return point;
    }

    private string Label(PointChoice point)
    {
        var data = RoomEventMap.Find(Player.RunState, point.Point.coord)!;
        return Text("POSITION", ("Row", point.Row + 1), ("Column", point.Column + 1),
            ("Room", RoomEventMap.TypeName(data.Type).GetFormattedText())).GetFormattedText();
    }

    private Task Done()
    {
        Finish("KEPT");
        return Task.CompletedTask;
    }

    private void SelectPoint(PointChoice? first, int page)
    {
        var choices = _candidates.Where(c => first == null ||
            RoomEventMap.Find(Player.RunState, c.Point.coord)?.Type != RoomEventMap.Find(Player.RunState, first.Value.Point.coord)?.Type)
            .ToArray();
        if (choices.Length == 0) { Finish("KEPT"); return; }
        const int size = 3;
        List<EventOption> options = [];
        foreach (var point in choices.Skip(page * size).Take(size))
        {
            options.Add(Choice("POINT", () =>
            {
                if (first == null) SelectPoint(point, 0);
                else Confirm(first.Value, point);
                return Task.CompletedTask;
            }, Text("SELECT", ("Point", Label(point))), choiceId: $"{point.Row}_{point.Column}"));
        }
        if (choices.Length > size)
            options.Add(Choice("NEXT", () =>
            {
                SelectPoint(first, (page + 1) * size < choices.Length ? page + 1 : 0);
                return Task.CompletedTask;
            }));
        if (first != null) options.Add(Choice("AGAIN", Reset));
        options.Add(Choice("DONE", Done));
        SetEventState(first == null ? Text("REVEALED") : Text("SECOND", ("First", Label(first.Value))), options);
    }

    private Task Reset()
    {
        SelectPoint(null, 0);
        return Task.CompletedTask;
    }

    private void Confirm(PointChoice a, PointChoice b)
    {
        var run = Player.RunState;
        var quotes = run.Players.Select(p => PriceFor(p, 40)).ToArray();
        var own = PriceFor(Player, 40);
        SetEventState(Text("EXCHANGE", ("First", Label(a)), ("Second", Label(b))),
            [Choice("BUY", quotes.All(q => q.Affordable) ? async () =>
            {
                // Shared event callbacks run once per seat. The first seat handles the single map mutation.
                if (Player == run.Players[0])
                {
                    if (run.Players.Where((p,i) => !PpMerchant.CanPay(p,quotes[i])).Any()) { await Done(); return; }
                    for (int i = 0; i < quotes.Length; ++i) await PayPrice(run.Players[i], quotes[i]);
                    RoomEventMap.Exchange(run, a.Point.coord, b.Point.coord);
                }
                Finish("SWAPPED");
            } : null, Text("BUY", ("Gold", own.Gold), ("Pp", own.Pp))),
            CyclePayment(() => Confirm(a,b)), Choice("AGAIN", Reset), Choice("DONE", Done)]);
    }

    private Task Spread()
    {
        foreach (var candidate in _candidates)
            RoomEventMap.Reveal(Player.RunState, candidate.Point);
        if (Player == Player.RunState.Players[0])
        {
            var save = RoomEventProgress.Get(Player);
            save.PreviewJumps = 3;
            save.PreviewAct = Player.RunState.CurrentActIndex;
            save.PreviewLastRow = Player.RunState.CurrentMapCoord?.row ?? -1;
            save.PreviewRelicPending = true;
            RoomEventProgress.Store(Player);
        }
        FinishMode();
        return Task.CompletedTask;
    }
}

public sealed class RateChange() : RoomEvent("RATE_CHANGE", 2)
{
    public override bool IsShared => true;

    protected override bool HasRankedIntro => true;
    protected override IReadOnlyList<EventOption> GenerateInitialOptions()
    {
        if (Light) return [Choice("DT", () => Set(1), tips: ModelDb.Relic<FastPractice>().HoverTips),
            Choice("NM", () => Set(0)), Choice("HT", () => Set(-1), tips: ModelDb.Relic<SlowPractice>().HoverTips)];
        return [Choice("FAST", () => Set(1), Text($"FAST.{Mode}"), WithRules()),
            Choice("SLOW", () => Set(-1), Text($"SLOW.{Mode}"), WithRules()),
            Choice("NEUTRAL", () => Set(0), Text("NEUTRAL_RULE"))];
    }

    private async Task Set(int direction)
    {
        if (direction != 0)
        {
            var save = RoomEventProgress.Get(Player);
            save.Tempo = direction * (Light ? 3 : 2);
            save.TempoBattles = Light ? 3 : 2;
            save.TempoAct = Light ? -1 : Player.RunState.CurrentActIndex;
            RoomEventProgress.Store(Player);
            if (Light)
            {
                RelicModel item = direction > 0 ? ModelDb.Relic<FastPractice>() : ModelDb.Relic<SlowPractice>();
                await RelicCmd.Obtain(item.ToMutable(), Player);
            }
        }
        Finish(direction == 0 ? Light ? "NM" : "NEUTRAL" : $"{Mode}_{(direction > 0 ? "FAST" : "SLOW")}");
    }
}

public sealed partial class PracticeTail() : RoomEvent("PRACTICE_TAIL", 3)
{
    public override bool IsShared => true;

    public override bool IsAllowed(IRunState runState) =>
        base.IsAllowed(runState) && (Character.LightMode.Active(runState)
            ? PracticeSections.For(runState.Act.BossEncounter).Length > 0
            : RoomEventMap.BossCamp(runState) != null);

    protected override IReadOnlyList<EventOption> GenerateInitialOptions() => Light
        ? PracticeOptions()
        : [Choice("GO", Go, tips: WithRules()), Choice("FULL", Full)];

    private Task Full()
    {
        var save = RoomEventProgress.Get(Player);
        save.FullPracticeAct = Player.RunState.CurrentActIndex;
        save.FullPracticeLight = Light;
        save.FullPracticeWins = 0;
        RoomEventProgress.Store(Player);
        Finish("FULL");
        return Task.CompletedTask;
    }

    private async Task Go()
    {
        if (RoomEventMap.BossCamp(Player.RunState) is { } camp)
        {
            var save = RoomEventProgress.Get(Player);
            save.SkipToRow = camp.coord.row;
            save.SkipToColumn = camp.coord.col;
            if (!Light)
            {
                int skipped = Math.Max(0, camp.coord.row - (Player.RunState.CurrentMapCoord?.row ?? 0) - 1);
                save.BossBuff = Math.Min(skipped * 2, 10);
                save.BossBuffAct = Player.RunState.CurrentActIndex;
                await CreatureCmd.SetCurrentHp(Player.Creature, Player.Creature.MaxHp);
            }
            RoomEventProgress.Store(Player);
        }
        FinishMode();
    }
}

public sealed class TestPlay() : RoomEvent("TEST_PLAY", 0)
{
    protected override IReadOnlyList<EventOption> GenerateInitialOptions() =>
        [Choice("TRY", Try, tips: WithRules()), Choice("SUBMIT", Submit)];

    private Task Submit()
    {
        var save = RoomEventProgress.Get(Player);
        save.SubmitLight = Light;
        save.SubmitBattles = Light ? 1 : 2;
        RoomEventProgress.Store(Player);
        Finish("SUBMIT");
        return Task.CompletedTask;
    }

    private Task Try()
    {
        var save = RoomEventProgress.Get(Player);
        save.TrialLight = Light;
        save.TrialBattles = Light ? 1 : 2;
        RoomEventProgress.Store(Player);
        Finish($"{Mode}_START");
        return Task.CompletedTask;
    }
}

internal sealed record RevealedRoom(int Act, int Row, int Column, RoomType Type, bool PaysGold = false);

internal static class RoomEventMap
{
    internal static MapPoint? BossCamp(IRunState run)
    {
        if (run.CurrentMapCoord is not { } current)
            return null;
        var boss = run.Map.BossMapPoint;
        int row = boss.coord.row - 1;
        return row <= current.row ? null : run.Map.GetPointsInRow(row)
            .Where(p => p.PointType == MapPointType.RestSite && p.Children.Contains(boss))
            .OrderBy(p => Math.Abs(p.coord.col - current.col)).ThenBy(p => p.coord.col).FirstOrDefault();
    }

    internal static RoomType PreviewType(IRunState run, MapPoint point)
    {
        var odds = run.Odds.UnknownMapPoint;
        var rng = new Rng(run.Rng.Seed, $"PippiPreview/{run.CurrentActIndex}/{point.coord.row}/{point.coord.col}");
        var copy = new UnknownMapPointOdds(rng)
        {
            MonsterOdds = odds.MonsterOdds, EliteOdds = odds.EliteOdds,
            TreasureOdds = odds.TreasureOdds, ShopOdds = odds.ShopOdds
        };
        IEnumerable<RoomType> barred = point.Children.Any(child => child.PointType == MapPointType.Shop)
            ? [RoomType.Shop] : [];
        return copy.Roll(barred, run);
    }

    internal static RevealedRoom Reveal(IRunState run, MapPoint point, RoomType? known = null, bool paysGold = false)
    {
        if (Find(run, point.coord) is { } existing)
            return existing;
        var owner = run.Players[0];
        var save = RoomEventProgress.Get(owner);
        var revealed = new RevealedRoom(run.CurrentActIndex, point.coord.row, point.coord.col,
            known ?? PreviewType(run, point), paysGold);
        save.RevealedRooms.Add(revealed);
        RoomEventProgress.Store(owner);
        if (NMapScreen.Instance is { } map)
        {
            if (MapPoints(map).TryGetValue(point.coord, out var node) && node is NNormalMapPoint normal)
                UpdateMapIcon(normal);
            PreviewMapDisplay.RefreshLegend(map, run);
        }
        return revealed;
    }

    internal static void Exchange(IRunState run, MapCoord a, MapCoord b)
    {
        var data = RoomEventProgress.Get(run.Players[0]).RevealedRooms;
        var first = Find(run, a);
        var second = Find(run, b);
        if (first == null || second == null || first.Type == second.Type) return;
        data[data.IndexOf(first)] = first with { Type = second.Type };
        data[data.IndexOf(second)] = second with { Type = first.Type };
        RoomEventProgress.Store(run.Players[0]);
        if (NMapScreen.Instance is not { } map) return;
        foreach (var coord in new[] { a, b })
            if (MapPoints(map).TryGetValue(coord, out var node) && node is NNormalMapPoint normal)
                UpdateMapIcon(normal);
        PreviewMapDisplay.RefreshLegend(map, run);
    }

    internal static LocString TypeName(RoomType type) =>
        RoomEventProgress.Text("PREVIEW", $"TYPE.{type.ToString().ToUpperInvariant()}");

    internal static RevealedRoom? Find(IRunState run, MapCoord coord) => run.Players.Count == 0 ? null :
        RoomEventProgress.Get(run.Players[0]).RevealedRooms.FirstOrDefault(p =>
            p.Act == run.CurrentActIndex && p.Row == coord.row && p.Column == coord.col);

    internal static bool CanJump(IRunState run) => run.Players.Count > 0 &&
        RoomEventProgress.Get(run.Players[0]) is { PreviewJumps: > 0 } save && save.PreviewAct == run.CurrentActIndex;

    internal static async Task BeforeRoomEntered(RunState run, AbstractRoom room)
    {
        if (run.CurrentRoomCount != 1 || run.CurrentMapCoord is not { } coord || run.Players.Count == 0)
            return;
        var owner = run.Players[0];
        var save = RoomEventProgress.Get(owner);
        var heard = Find(run, coord);
        if (heard is { PaysGold: true } && room.RoomType == heard.Type)
        {
            save.RevealedRooms[save.RevealedRooms.IndexOf(heard)] = heard with { PaysGold = false };
            RoomEventProgress.Store(owner);
            foreach (var player in run.Players)
                await PlayerCmd.GainGold(150, player);
        }
        if (save.PreviewAct != run.CurrentActIndex || !save.PreviewRelicPending || heard == null)
            return;
        save.PreviewRelicPending = false;
        RoomEventProgress.Store(owner);
        foreach (var player in run.Players)
            if (RoomRelics.Roll(player, player.PlayerRng.Rewards, RelicRarity.Rare, 1).FirstOrDefault() is { } relic)
                await RelicCmd.Obtain(relic.ToMutable(), player);
    }

    internal static Task AfterRoomEntered(RunState run, AbstractRoom room)
    {
        if (run.CurrentRoomCount != 1 || run.CurrentMapCoord is not { } coord || run.Players.Count == 0)
            return Task.CompletedTask;
        var owner = run.Players[0];
        var save = RoomEventProgress.Get(owner);
        if (CanJump(run) && save.PreviewLastRow != coord.row)
        {
            --save.PreviewJumps;
            save.PreviewLastRow = coord.row;
            RoomEventProgress.Store(owner);
        }
        foreach (var player in run.Players)
        {
            var playerSave = RoomEventProgress.Get(player);
            if (playerSave.SkipToRow != coord.row || playerSave.SkipToColumn != coord.col)
                continue;
            playerSave.SkipToRow = playerSave.SkipToColumn = -1;
            RoomEventProgress.Store(player);
        }
        return Task.CompletedTask;
    }

    [HarmonyPatch(typeof(RunManager), "RollRoomTypeFor")]
    private static class RollLocked
    {
        private static void Postfix(RunManager __instance, MapPointType pointType, ref RoomType __result)
        {
            if (pointType == MapPointType.Unknown && __instance.DebugOnlyGetState() is { CurrentMapCoord: { } c } run &&
                Find(run, c) is { } locked)
                __result = locked.Type;
        }
    }

    [HarmonyPatch(typeof(NNormalMapPoint), "UpdateIcon")]
    private static class ShowLockedRoom
    {
        private static void Postfix(NNormalMapPoint __instance, IRunState ____runState,
            TextureRect ____icon, TextureRect ____outline)
        {
            if (__instance.Point.PointType == MapPointType.Unknown &&
                Find(____runState, __instance.Point.coord) is { } locked)
                PreviewMapDisplay.ApplyIcons(locked.Type, ____icon, ____outline);
        }
    }

    [HarmonyPatch(typeof(NMapScreen), nameof(NMapScreen.SetMap))]
    private static class RefreshPreviewLegend
    {
        private static void Postfix(NMapScreen __instance, RunState ____runState) =>
            PreviewMapDisplay.RefreshLegend(__instance, ____runState);
    }

    private static readonly AccessTools.FieldRef<NMapScreen, Dictionary<MapCoord, NMapPoint>> MapPoints =
        AccessTools.FieldRefAccess<NMapScreen, Dictionary<MapCoord, NMapPoint>>("_mapPointDictionary");
    private static readonly Action<NNormalMapPoint> UpdateMapIcon =
        AccessTools.Method(typeof(NNormalMapPoint), "UpdateIcon").CreateDelegate<Action<NNormalMapPoint>>();

    [HarmonyPatch(typeof(RunState), nameof(RunState.AppendToMapPointHistory))]
    private static class PadSkippedMapHistory
    {
        private static void Prefix(RunState __instance, List<List<MapPointHistoryEntry>> ____mapPointHistory)
        {
            if (__instance.CurrentMapCoord is not { } coord || __instance.Players.Count == 0 ||
                ____mapPointHistory.Count <= __instance.CurrentActIndex)
                return;
            var pending = RoomEventProgress.Get(__instance.Players[0]);
            if (pending.SkipToRow != coord.row || pending.SkipToColumn != coord.col)
                return;
            // Native map tooltips and room history address this list by row.
            var history = ____mapPointHistory[__instance.CurrentActIndex];
            while (history.Count < coord.row)
            {
                var skipped = new MapPointHistoryEntry(MapPointType.Unassigned, __instance);
                skipped.Rooms.Add(new MapPointRoomHistoryEntry { RoomType = RoomType.Map });
                history.Add(skipped);
            }
        }
    }

    [HarmonyPatch(typeof(RunManager), nameof(RunManager.Proceed))]
    private static class ProceedToCamp
    {
        private static bool Prefix(RunManager __instance)
        {
            if (__instance.DebugOnlyGetState() is not { } run || run.Players.Count == 0 ||
                RoomEventProgress.Get(run.Players[0]) is not { SkipToRow: >= 0 } save)
                return true;
            var destination = run.Map.GetPointsInRow(save.SkipToRow)
                .FirstOrDefault(p => p.coord.col == save.SkipToColumn && p.PointType == MapPointType.RestSite);
            if (destination == null || __instance.IsChangingRooms)
                return destination == null;
            __instance.MapSelectionSynchronizer.OnLocalPlayerVotedFor(destination.coord);
            return false;
        }
    }
}
