using System.Runtime.CompilerServices;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Multiplayer.Game;
using MegaCrit.Sts2.Core.Nodes.Screens.Map;
using MegaCrit.Sts2.Core.Rewards;
using MegaCrit.Sts2.Core.Platform;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Saves;
using MegaCrit.Sts2.Core.Saves.Runs;
using Pippi.PippiCode.Progression;

namespace Pippi.PippiCode.Ancients;

public sealed class DanTrial : TwinRelic
{
    private bool _hasTriggered;
    public override bool HasUponPickupEffect => !Revised;
    public override bool IsUsedUp => Revised ? TrialAct == Owner.RunState.CurrentActIndex + 1 : HasTriggered;

    // The old field still belongs to non-Pippi and legacy runs.
    [SavedProperty]
    public bool HasTriggered
    {
        get => _hasTriggered;
        set
        {
            AssertMutable();
            _hasTriggered = value;
            Status = value && !Revised ? RelicStatus.Disabled : RelicStatus.Normal;
        }
    }

    [SavedProperty] public int TrialAct { get; set; }
    [SavedProperty] public int TrialFloor { get; set; }

    public override bool IsAllowedAtNeow(Player player) =>
        base.IsAllowedAtNeow(player) && (LightHandLimit.Enabled(player) || player.Creature.CurrentHp > 10);

    public override Task AfterObtained() => Revised ? Task.CompletedTask : LoseHp(10);

    internal static bool IsRematch(Player player, AbstractRoom? room) =>
        room is CombatRoom { RoomType: RoomType.Elite } &&
        player.GetRelic<DanTrial>() is { IsMelted: false, Revised: true } trial &&
        trial.TrialAct == player.RunState.CurrentActIndex + 1 && trial.TrialFloor == player.RunState.TotalFloor;

    public override bool TryModifyRewards(Player player, List<Reward> rewards, AbstractRoom? room)
    {
        if (Revised)
        {
            if (player != Owner || !IsRematch(player,room)) return false;
            int goldIndex = rewards.FindIndex(r => r is GoldReward gold && !gold.ToSerializable().WasGoldStolenBack);
            if (goldIndex < 0) return false;
            var amount = ((GoldReward)rewards[goldIndex]).Amount;
            rewards[goldIndex] = new GoldReward(amount * 2, player);
            Flash();
            return true;
        }
        if (player != Owner || room?.RoomType != RoomType.Elite ||
            (Light && (HasTriggered || Owner.RunState.CurrentActIndex != 0)))
            return false;

        rewards.Add(new RelicReward(RelicRarity.Rare, player));
        if (Light)
        {
            var options = CardCreationOptions.ForNonCombatWithUniformOdds([player.Character.CardPool],
                static card => card.Rarity == CardRarity.Rare);
            rewards.Add(new CardReward(options, 3, player));
            HasTriggered = true;
        }
        Flash();
        return true;
    }

    // Roll another set before reward-modifying hooks. Never duplicate the
    // room's extra rewards, stolen gold, or the victory/after-combat hooks.
    [HarmonyPatch(typeof(RewardsSet), nameof(RewardsSet.WithRewardsFromRoom))]
    private static class DuplicateBase
    {
        private static readonly Func<RewardsSet,Player,AbstractRoom,List<Reward>> Generate =
            AccessTools.DeclaredMethod(typeof(RewardsSet),"GenerateRewardsFor")
                .CreateDelegate<Func<RewardsSet,Player,AbstractRoom,List<Reward>>>();

        private static void Postfix(RewardsSet __instance, AbstractRoom room)
        {
            if (!IsRematch(__instance.Player,room)) return;
            __instance.Rewards.AddRange(Generate(__instance,__instance.Player,room).Where(r => r is not GoldReward));
        }
    }

    private static readonly ConditionalWeakTable<CombatRoom,DanTrialVote> Ballots = new();

    private static DanTrial[] Eligible(RunState run) => run.Players
        .Select(p => p.GetRelic<DanTrial>()).OfType<DanTrial>()
        .Where(t => !t.IsMelted && t.Revised && t.TrialAct != run.CurrentActIndex + 1).ToArray();

    // Victory enables map travel even before the rewards screen opens. Keep the
    // map viewable, but don't allow a route vote to bypass the rematch decision.
    [HarmonyPatch(typeof(NMapScreen), nameof(NMapScreen.SetTravelEnabled))]
    private static class HoldTravel
    {
        private static void Prefix(ref bool enabled)
        {
            if (enabled && RunManager.Instance.DebugOnlyGetState() is { CurrentRoomCount: 1,
                CurrentRoom: CombatRoom { RoomType: RoomType.Elite, IsPreFinished: true } room } run &&
                (Ballots.TryGetValue(room, out var vote) ? !vote.MapReleased : Eligible(run).Length != 0))
                enabled = false;
        }
    }

    [HarmonyPatch(typeof(RunManager), nameof(RunManager.ProceedFromTerminalRewardsScreenAsync))]
    private static class Challenge
    {
        private static bool Prefix(RunManager __instance, ref Task __result)
        {
            if (__instance.DebugOnlyGetState() is not { CurrentRoomCount: 1,
                CurrentRoom: CombatRoom { RoomType: RoomType.Elite, IsPreFinished: true } room } run)
                return true;
            // Check the existing transition first. Rematch spends TrialAct before
            // the fade, so checking eligibility first let a second click go to map.
            if (Ballots.TryGetValue(room, out var pending))
            {
                if (pending.MapReleased) return true;
                __result = pending.Transition;
                return false;
            }
            var trials = Eligible(run);
            if (trials.Length == 0) return true;
            var vote = new DanTrialVote();
            Ballots.Add(room,vote);
            __result = vote.Transition = Offer(__instance,run,room,trials,vote);
            return false;
        }

        private static async Task Offer(RunManager manager, RunState run, CombatRoom room, DanTrial[] trials, DanTrialVote vote)
        {
            LocString Message(string key) => new("relics", trials[0].Id.Entry + "." + key);
            var body = VoteDetails(run,trials);
            bool accepted;
            if (manager.NetService.Type is NetGameType.Host or NetGameType.Client)
            {
                var local = await PpSharedEvents.AskLocally(Message("title"),body,Message("challenge"),Message("continue"));
                if (manager.DebugOnlyGetState() != run || run.CurrentRoom != room || !manager.NetService.IsConnected) return;
                accepted = await DanTrialNetwork.Vote(manager,run,room,local);
                if (manager.DebugOnlyGetState() != run || !manager.NetService.IsConnected) return;
            }
            else
            {
                var votes = await Task.WhenAll(run.Players.Select(p => PpSharedEvents.Confirm(p,
                    Message("title"),body,Message("challenge"),Message("continue"))));
                accepted = votes.All(v => v);
            }
            if (manager.DebugOnlyGetState() != run || run.CurrentRoom != room) return;
            if (!accepted)
            {
                vote.MapReleased = true;
                manager.Proceed();
                return;
            }
            await Rematch(manager,run,room,trials);
        }
    }

    private sealed class DanTrialVote
    {
        internal Task Transition = Task.CompletedTask;
        internal bool MapReleased;
    }

    internal static LocString VoteDetails(RunState run, DanTrial[] trials)
    {
        // Use exactly the eligible owners consumed by Rematch, not every player
        // who has ever used the relic. Display per seat even for duplicate characters.
        var owners = trials.Select(t => t.Owner).ToHashSet();
        var prompt = new LocString("gameplay_ui", "PIPPI_PP.trialVote");
        if (run.Players.Count > 4)
        {
            // Keep the native dialog compact for expanded lobbies. Seat numbers
            // match the regular prompt even if several players share a character.
            var groups = run.Players.Select((p, i) => (Seat: i + 1, Multiplier: owners.Contains(p) ? 2 : 1))
                .GroupBy(row => row.Multiplier).OrderByDescending(group => group.Key);
            prompt.Add("Seats", string.Join("\n", groups.Select(group =>
            {
                var line = new LocString("gameplay_ui", "PIPPI_PP.trialGroup");
                line.Add("Seats", string.Join(", ", group.Select(row => row.Seat)));
                line.Add("Multiplier", group.Key);
                return line.GetFormattedText();
            })));
            return prompt;
        }
        var rows = run.Players.Select((p, i) =>
        {
            var name = PlatformUtil.GetPlayerName(RunManager.Instance.NetService.Platform, p.NetId) ?? "";
            name = name.Replace("[", "［").Replace("]", "］").Replace("\n", " ").Replace("\r", " ");
            var line = new LocString("gameplay_ui", "PIPPI_PP.trialSeat");
            line.Add("Seat", i + 1);
            line.Add("Name", name);
            line.Add("Multiplier", owners.Contains(p) ? 2 : 1);
            return line.GetFormattedText();
        });
        prompt.Add("Seats", string.Join("\n", rows));
        return prompt;
    }

    private static async Task Rematch(RunManager manager, RunState run, CombatRoom room, DanTrial[] trials)
    {
        var repeat = new CombatRoom(ModelDb.GetById<EncounterModel>(room.Encounter.Id).ToMutable(), run)
            { ShouldResumeParentEventAfterCombat = false };
        foreach (var trial in trials)
        {
            trial.TrialAct = run.CurrentActIndex + 1;
            trial.TrialFloor = run.TotalFloor;
            trial.Flash();
        }
        NMapScreen.Instance?.SetTravelEnabled(false);
        manager.RewardsSetSynchronizer.BeforeLeavingRoom();
        await room.Exit(run);
        await manager.EnterRoomWithoutExitingCurrentRoom(repeat, true);
    }

    // Persist the repeat before any draw, energy payment or turn start.
    // The parent is a finished elite with no outstanding rewards, not an
    // event. A resumed save needs only the new combat at the same map node.
    [HarmonyPatch(typeof(Hook),nameof(Hook.BeforeRoomEntered))]
    private static class Checkpoint
    {
        private static void Postfix(IRunState runState, AbstractRoom room, ref Task __result)
        {
            if (runState is RunState { CurrentRoomCount: > 1 } &&
                room is CombatRoom { IsPreFinished:false, ShouldResumeParentEventAfterCombat:false } &&
                runState.Players.Any(p => IsRematch(p,room)))
                __result = Save(__result,room);
        }

        private static async Task Save(Task effects, AbstractRoom room)
        {
            await effects;
            var manager = RunManager.Instance;
            if (manager.ShouldSave) await SaveManager.Instance.SaveRun(room,saveProgress:false);
            // A nested event battle normally inherits an open recording. Here
            // the first elite has already ended and the writer has been reset.
            if (manager.CombatReplayWriter.IsEnabled)
                manager.CombatReplayWriter.RecordInitialState(manager.ToSave(room));
        }
    }
}
