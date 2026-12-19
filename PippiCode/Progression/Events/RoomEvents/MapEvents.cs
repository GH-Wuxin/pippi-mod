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
    private readonly List<RevealedRoom> _heard = [];
    public override bool IsShared => true;

    public override bool IsAllowed(IRunState runState) =>
        base.IsAllowed(runState) && Available(runState, all: !Character.LightMode.Active(runState)).Any();

    protected override IReadOnlyList<EventOption> GenerateInitialOptions()
    {
        _candidates = Available(Player.RunState, all: !Light)
            .Select(p => new PointChoice(p.coord.row, p.coord.col, p)).ToList();
        if (_candidates.Count == 0)
            return [Leave()];
        if (!Light)
            return [Choice("SPREAD", Spread, tips: WithRules()), Choice("MONEY", Money)];
        var near = Nearest();
        var free = Choice("NEAR", () => ListenFree(near),
            Text("NEAR_RULE", ("Row", near.Row + 1), ("Column", near.Column + 1)));
        if (_candidates.Count == 1) return [free, Leave()];
        return Player.RunState.Players.All(p => p.Gold >= 20)
            ? [free, .. Selections(), Leave()] : [free, Choice("PAY", null), Leave()];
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

    private Task ListenFree(PointChoice choice)
    {
        var heard = RoomEventMap.Reveal(Player.RunState, choice.Point);
        SetEventFinished(Text("END.NEAR", ("Row", choice.Row + 1), ("Column", choice.Column + 1),
            ("Room", RoomEventMap.TypeName(heard.Type).GetFormattedText())));
        return Task.CompletedTask;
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

    internal static IEnumerable<MapPoint> Available(IRunState run, bool all)
    {
        int row = run.CurrentMapCoord?.row ?? 0;
        // Light: follow actual outgoing edges. Adjacent columns can belong to
        // a completely separate route, including routes which merge much later.
        HashSet<MapPoint>? accessible = null;
        if (!all)
        {
            if (run.CurrentMapPoint is not { } current) yield break;
            accessible = [];
            var queue = new Queue<MapPoint>(current.Children);
            while (queue.TryDequeue(out var next))
            {
                if (next.coord.row > row + 2 || !accessible.Add(next)) continue;
                foreach (var child in next.Children) queue.Enqueue(child);
            }
        }
        for (int i = row + 1; i < run.Map.GetRowCount() && (all || i <= row + 2); ++i)
            foreach (var point in run.Map.GetPointsInRow(i).Where(p => p.PointType == MapPointType.Unknown && (accessible == null || accessible.Contains(p)) &&
                             RoomEventMap.Find(run, p.coord) == null)
                         .OrderBy(p => p.coord.col))
                yield return point;
    }

    private IReadOnlyList<EventOption> Selections()
    {
        string pointLabel = _heard.Count == 0 ? "POINT_FIRST" : "POINT";
        var options = _candidates.Select(c => Choice("LISTEN", () => SelectNode(c),
            Text(pointLabel, ("Row", c.Row + 1), ("Column", c.Column + 1)), choiceId: $"{c.Row}_{c.Column}")).ToList();
        if (_heard.Count > 0)
            options.Add(Choice("DONE", Done));
        return options;
    }

    private async Task SelectNode(PointChoice choice)
    {
        if (_heard.Count == 0)
            await PlayerCmd.LoseGold(20, Player, GoldLossType.Spent);
        _heard.Add(RoomEventMap.Reveal(Player.RunState, choice.Point));
        _candidates.Remove(choice);
        if (_heard.Count >= 2 || _candidates.Count == 0)
            SetEventFinished(HeardDescription());
        else
            SetEventState(HeardDescription(), Selections());
    }

    private Task Done()
    {
        SetEventFinished(HeardDescription());
        return Task.CompletedTask;
    }

    private LocString HeardDescription()
    {
        var results = _heard.Select(room => Text("HEARD_POINT", ("Row", room.Row + 1), ("Column", room.Column + 1),
            ("Room", RoomEventMap.TypeName(room.Type).GetFormattedText())).GetFormattedText());
        return Text("HEARD", ("Story", Text("END.LIGHT").GetFormattedText()), ("Results", string.Join("\n", results)));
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

    protected override IReadOnlyList<EventOption> GenerateInitialOptions() =>
        [Choice("FAST", () => Set(1), Text($"FAST.{Mode}"), WithRules()),
            Choice("SLOW", () => Set(-1), Text($"SLOW.{Mode}"), WithRules()),
            Choice("NEUTRAL", () => Set(0), Text("NEUTRAL_RULE"))];

    private Task Set(int direction)
    {
        if (direction != 0)
        {
            var save = RoomEventProgress.Get(Player);
            save.Tempo = direction * (Light ? 1 : 2);
            save.TempoBattles = 2;
            save.TempoAct = Light ? -1 : Player.RunState.CurrentActIndex;
            RoomEventProgress.Store(Player);
        }
        Finish(direction == 0 ? "NEUTRAL" : $"{Mode}_{(direction > 0 ? "FAST" : "SLOW")}");
        return Task.CompletedTask;
    }
}

public sealed class PracticeTail() : RoomEvent("PRACTICE_TAIL", 3)
{
    public override bool IsShared => true;

    private static IEnumerable<RelicModel> Tradeable(Player player) =>
        player.Relics.Where(r => r.Rarity is RelicRarity.Common or RelicRarity.Uncommon or RelicRarity.Rare);

    public override bool IsAllowed(IRunState runState) =>
        base.IsAllowed(runState) && RoomEventMap.BossCamp(runState) != null;

    protected override IReadOnlyList<EventOption> GenerateInitialOptions() => Light
        ? [Choice("TRADE", Player.RunState.Players.All(p => Tradeable(p).Any()) ? Offer : null, tips: WithRules()),
            Choice("FULL", Full), Leave()]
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

    private async Task Offer()
    {
        var picked = await RelicSelectCmd.FromChooseARelicScreen(Player, Tradeable(Player).ToArray());
        if (picked == null)
        {
            Show("INTRO", GenerateInitialOptions());
            return;
        }
        await RelicCmd.Remove(picked);
        await Go();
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
