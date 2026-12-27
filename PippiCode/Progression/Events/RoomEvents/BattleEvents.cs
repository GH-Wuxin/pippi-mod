using BaseLib.Abstracts;
using BaseLib.Patches.Content;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.Events;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Multiplayer.Game;
using MegaCrit.Sts2.Core.Random;
using MegaCrit.Sts2.Core.Rewards;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Saves.Runs;
using MegaCrit.Sts2.Core.Saves;
using Pippi.PippiCode.Character;

namespace Pippi.PippiCode.Progression.Events;

public sealed class BanOne() : RoomEvent("BAN_ONE", 2)
{
    protected override bool HasRankedIntro => true;
    private sealed record Lineup(EncounterModel Encounter, RelicModel[] Relics);
    private Lineup[] _offers = [];
    private int _fight;
    internal IReadOnlyList<RelicModel> FightRewards => _offers.Length == 0 ? [] : _offers[_fight].Relics;
    public override bool IsShared => true;

    public override bool IsAllowed(IRunState runState) => base.IsAllowed(runState) &&
        runState.Act.AllRegularEncounters.Any() && runState.Act.AllEliteEncounters.DistinctBy(e => e.Id).Count() >= 2 &&
        (LightMode.Active(runState) ? runState.Act.AllRegularEncounters.DistinctBy(e => e.Id).Count() >= 2 :
        runState.Players.All(p => RoomRelics.Available(p, RelicRarity.Common).Count >= 2 &&
            RoomRelics.Available(p, RelicRarity.Rare).Count >= 4));

    protected override IReadOnlyList<EventOption> GenerateInitialOptions()
    {
        var act = Player.RunState.Act;
        var select = RoomEventBattle.SharedRng(Player, Key);
        var regular = select.NextItem(act.AllRegularEncounters.OrderBy(e => e.Id.Entry, StringComparer.Ordinal));
        var elites = act.AllEliteEncounters.DistinctBy(e => e.Id)
            .OrderBy(e => e.Id.Entry, StringComparer.Ordinal).ToList();
        if (regular == null || elites.Count < 2)
            return [Leave()];
        var elite = elites[select.NextInt(elites.Count)];
        elites.Remove(elite);
        var second = elites[select.NextInt(elites.Count)];
        if (Light)
        {
            var choices = new[] { elite, second, regular }.Select((encounter, i) =>
                Choice("BAN", () =>
                {
                    BannedEncounter.Remove(Player, encounter);
                    Finish("BANNED");
                    return Task.CompletedTask;
                }, Text("PICK", ("Enemy", RoomEventBattle.EncounterName(Player, encounter)),
                    ("Kind", Text(i < 2 ? "ELITE" : "REGULAR_RANKED").GetFormattedText())), choiceId: i.ToString())).ToList();
            choices.Add(Choice("PASS", () => { Finish("PASS"); return Task.CompletedTask; }));
            return choices;
        }
        var rare = RoomRelics.Roll(Player, Rng, RelicRarity.Rare, 4);
        _offers =
        [
            new(regular, RoomRelics.Roll(Player, Rng, RelicRarity.Common, 2)),
            new(elite, rare.Take(2).ToArray()),
            new(second, rare.Skip(2).ToArray())
        ];
        return _offers.Select((offer, index) => Choice("BAN", () => Ban(index),
            Text("LINEUP", ("Enemy", RoomEventBattle.EncounterName(Player, offer.Encounter)),
                ("Kind", Text(index == 0 ? "REGULAR" : "ELITE")), ("Relics", Names(offer.Relics))),
            WithRules(offer.Relics.SelectMany(r => r.HoverTips)), index.ToString())).ToArray();
    }

    private static string Names(IEnumerable<RelicModel> relics) =>
        string.Join(" / ", relics.Select(r => r.Title.GetFormattedText()));

    private async Task Ban(int index)
    {
        int[] remaining = Enumerable.Range(0, 3).Where(i => i != index).ToArray();
        _fight = remaining[RoomEventBattle.SharedRng(Player, Key + ":remaining").NextInt(2)];
        if (Light)
        {
            Ready("ENTER");
            return;
        }
        var selection = _offers[index].Relics.Select(r => r.ToMutable()).ToArray();
        var prize = await RelicSelectCmd.FromChooseARelicScreen(Player, selection);
        if (prize != null)
            await RelicCmd.Obtain(prize, Player);
        Ready(prize != null ? "NORMAL_READY" : "ENTER");
    }

    private void Ready(string page)
    {
        var offered = _offers[_fight];
        Show(page, [Choice("FIGHT", () =>
        {
            EnterCombatWithoutExitingEvent(offered.Encounter, [], shouldResumeAfterCombat: true);
            return Task.CompletedTask;
        }, Text($"FIGHT_RULE.{Mode}", ("Enemy", RoomEventBattle.EncounterName(Player, offered.Encounter))),
            offered.Relics.SelectMany(r => r.HoverTips))]);
    }

    public override Task Resume(AbstractRoom exitedRoom)
    {
        if (exitedRoom is CombatRoom)
        {
            var save = RoomEventProgress.Get(Player);
            Finish(Light ? save.BattleEventResult == "BAN_LIGHT_TAKEN" ? "LIGHT_WIN" : "LIGHT_SKIP" : "NORMAL_WIN");
        }
        return Task.CompletedTask;
    }
}

internal sealed class BanRelicReward(Player player) : CustomReward(player)
{
    [CustomEnum] public static RewardType RelicChoice = default;
    private RoomEventSave Save => RoomEventProgress.Get(Player);
    private IEnumerable<RelicModel> Choices => Save.BattleChoices.Select(RelicModel.FromSerializable);

    protected override RewardType RewardType => RelicChoice;
    public override int RewardsSetIndex => 3;
    public override bool IsPopulated => true;
    public override LocString Description => new("gameplay_ui", "PIPPI_BAN_RELIC_REWARD");
    protected override IEnumerable<IHoverTip> ExtraHoverTips => Choices.SelectMany(relic => relic.HoverTips);
    public override CreateRewardFromSave<CustomReward> DeserializeMethod => FromSave;

    public override Control? CreateIcon()
    {
        var first = Choices.FirstOrDefault();
        return first == null ? null : new RelicReward(first, Player).CreateIcon();
    }

    public override void Populate() { }

    public override void MarkContentAsSeen()
    {
        foreach (var relic in Choices)
            SaveManager.Instance.MarkRelicAsSeen(relic);
    }

    protected override async Task<bool> OnSelect()
    {
        var choices = Choices.ToArray();
        if (choices.Length == 0)
            return true;
        var picked = await RelicSelectCmd.FromChooseARelicScreen(Player, choices);
        if (picked == null)
            return false;
        await RelicCmd.Obtain(picked, Player);
        Save.BattleEventResult = "BAN_LIGHT_TAKEN";
        RemoveFromRoom();
        return true;
    }

    public override void OnSkipped() => RemoveFromRoom();

    private void RemoveFromRoom()
    {
        Save.BattleChoices.Clear();
        if (Player.RunState.CurrentRoom is CombatRoom room && room.ExtraRewards.TryGetValue(Player, out var rewards))
            rewards.Remove(this);
        RoomEventProgress.Store(Player);
    }

    private static BanRelicReward FromSave(SerializableReward _, Player player) => new(player);
}

public sealed class CutVersion() : RoomEvent("CUT_VER", 2)
{
    private EncounterModel? _encounter;
    internal bool Short { get; private set; }
    internal bool IsLight => Light;
    protected override bool HasRankedIntro => true;
    internal int TurnLimit => Light ? 3 : 4;
    protected override LocString Rules => Text($"RULES.{Mode}", ("Turns", TurnLimit));
    public override bool IsShared => true;
    public override bool IsAllowed(IRunState runState) => base.IsAllowed(runState) && runState.Act.AllEliteEncounters.Any();

    protected override IReadOnlyList<EventOption> GenerateInitialOptions()
    {
        _encounter = RoomEventBattle.SharedRng(Player, Key)
            .NextItem(Player.RunState.Act.AllEliteEncounters.Where(e => !Light || !BannedEncounter.Matches(Player, e, 1)).OrderBy(e => e.Id.Entry, StringComparer.Ordinal));
        if (_encounter == null)
            return [Leave()];
        string enemy = RoomEventBattle.EncounterName(Player, _encounter);
        if (Light) return [
            Choice("FULL", () => Start(false), Text("FULL.LIGHT", ("Enemy", enemy)), WithRules()),
            Choice("SHORT", () => Start(true), Text("SHORT.LIGHT", ("Enemy", enemy), ("Turns", TurnLimit)), WithRules()),
            Leave()];
        return [Choice("FULL", () => Start(false), Text($"FULL.{Mode}", ("Enemy", enemy)), WithRules()),
            Choice("SHORT", () => Start(true), Text($"SHORT.{Mode}", ("Enemy", enemy), ("Turns", TurnLimit)), WithRules())];
    }

    private Task Start(bool shortVersion)
    {
        Short = shortVersion;
        EnterCombatWithoutExitingEvent(_encounter!, [], shouldResumeAfterCombat: true);
        return Task.CompletedTask;
    }

    public override Task Resume(AbstractRoom exitedRoom)
    {
        Finish(RoomEventProgress.Get(Player).BattleEventResult ?? $"{Mode}_FULL");
        return Task.CompletedTask;
    }
}

public sealed class FcWager() : RoomEvent("FC_WAGER", 3)
{
    private EncounterModel? _encounter;
    public override bool IsShared => true;
    private int Stake => Light ? 12 : 6;
    protected override bool HasRankedIntro => true;

    private IReadOnlyList<EventOption> RankedOptions()
    {
        EventOption StakeOption(bool timed)
        {
            var pair = WagerEncounter.Pair(Player, timed);
            var tip = Text("ENEMIES", ("Group", string.Join(" + ", pair.Select(e => RoomEventBattle.EncounterName(Player, e)))));
            return Choice(timed ? "S" : "BET", () => Bet(timed),
                Text(timed ? "TIMED" : "CLEAN"), [new HoverTip(Title, tip)]).ThatDecreasesMaxHp(timed ? 6 : 12);
        }
        return [StakeOption(false), StakeOption(true), Choice("PASS", async () =>
        {
            await LoseHp(8);
            if (!Player.Creature.IsDead) Finish("PASS");
        }).ThatDoesDamage(8)];
    }

    internal static RelicModel[] Eligible(Player p, IEnumerable<SerializableRelic> offers) => offers
        .Select(RelicModel.FromSerializable)
        .Where(r => r.IsAllowed(p.RunState) && (r.IsStackable || p.Relics.All(old => old.Id != r.Id))).ToArray();

    public override bool IsAllowed(IRunState runState) =>
        base.IsAllowed(runState) && (LightMode.Active(runState)
            ? runState.Players.All(p => p.Creature.MaxHp > 12 && WagerGifts.Available(p, true).Count >= 3 &&
                WagerGifts.Available(p, false).Count >= 3) &&
              WagerEncounter.Pair(runState.Players[0], false).Length == 2 &&
              WagerEncounter.Pair(runState.Players[0], true).Length == 2
            : runState.Act.AllRegularEncounters.Any() && runState.Players.All(p => p.Creature.MaxHp > 6 &&
                Eligible(p, RoomEventProgress.Get(p).PassedGifts).Length != 0));

    protected override IReadOnlyList<EventOption> GenerateInitialOptions()
    {
        if (Light) return RankedOptions();
        _encounter = RoomEventBattle.SharedRng(Player, Key)
            .NextItem(Player.RunState.Act.AllRegularEncounters.OrderBy(e => e.Id.Entry, StringComparer.Ordinal));
        var gifts = Eligible(Player, RoomEventProgress.Get(Player).PassedGifts);
        if (_encounter == null || gifts.Length == 0)
            return [Leave()];
        var enemy = RoomEventBattle.EncounterName(Player, _encounter);
        var tips = gifts.SelectMany(r => r.HoverTips).ToArray();
        return [Choice("BET", () => Bet(false), Text($"STAKES.{Mode}", ("Enemy", enemy)),
                WithRules(tips)).ThatDecreasesMaxHp(Stake),
            Choice("S", () => Bet(true), Text($"S_RULE.{Mode}", ("Enemy", enemy)), tips).ThatDecreasesMaxHp(6)];
    }

    private async Task Bet(bool timed)
    {
        RoomEventProgress.Get(Player).TimedWager = timed;
        RoomEventProgress.Store(Player);
        await CreatureCmd.LoseMaxHp(new ThrowingPlayerChoiceContext(), Player.Creature, timed ? 6 : Stake, null);
        EnterCombatWithoutExitingEvent(Light ? ModelDb.Encounter<WagerEncounter>() : _encounter!, [], shouldResumeAfterCombat: true);
    }

    public override Task Resume(AbstractRoom exitedRoom)
    {
        var save = RoomEventProgress.Get(Player);
        string ending = save.BattleEventResult ?? $"{Mode}_HURT";
        if (Light && exitedRoom is CombatRoom { Encounter: WagerEncounter })
        {
            if (save.BattleChoices.Count == 0) Finish("LOST_BET");
            else OfferReward(ending == "S_LIGHT");
            return Task.CompletedTask;
        }
        var gifts = Eligible(Player, save.BattleChoices);
        if (ending == "S_LIGHT" && gifts.Length > 0)
            return GrantRandom(gifts, save);
        if (gifts.Length == 0)
            Finish(ending);
        else
        {
            int count = !Light && ending == "CLEAN" ? Math.Min(2, gifts.Length) : 1;
            Show(ending, [Choice("GIFT", () => TakeGift(ending, gifts),
                Text("GIFT_RULE", ("Count", count)), gifts.SelectMany(r => r.HoverTips))]);
        }
        return Task.CompletedTask;
    }

    private void OfferReward(bool clean)
    {
        var gifts = RoomEventProgress.Get(Player).BattleChoices.Select(RelicModel.FromSerializable)
            .Select(r => clean ? Act4.PurifiedGifts.Preview(r.CanonicalInstance) : r).ToArray();
        Show("WON_BET", [Choice("GIFT", async () =>
        {
            var chosen = await RelicSelectCmd.FromChooseARelicScreen(Player, gifts);
            if (chosen == null) { OfferReward(clean); return; }
            if (clean) Act4.PurifiedGifts.Mark(Player, chosen);
            await RelicCmd.Obtain(chosen, Player);
            Done();
        }, Text("CHOOSE"), gifts.SelectMany(r => r.HoverTips)),
        Choice("SKIP", () => { Done(); return Task.CompletedTask; })]);
        void Done()
        {
            RoomEventProgress.Get(Player).BattleChoices.Clear();
            RoomEventProgress.Store(Player);
            Finish("COLLECTED");
        }
    }

    private async Task GrantRandom(RelicModel[] gifts, RoomEventSave save)
    {
        var gift = Player.PlayerRng.Rewards.NextItem(gifts)!;
        await RelicCmd.Obtain(gift, Player);
        save.PassedGifts.RemoveAll(s => s.Id == gift.Id);
        save.BattleChoices.Clear();
        RoomEventProgress.Store(Player);
        Finish("S_LIGHT");
    }

    private async Task TakeGift(string ending, IReadOnlyList<RelicModel> gifts)
    {
        var picked = await RelicSelectCmd.FromChooseARelicScreen(Player, gifts);
        if (picked != null)
        {
            await RelicCmd.Obtain(picked, Player);
            var save = RoomEventProgress.Get(Player);
            save.BattleChoices.RemoveAll(s => s.Id == picked.Id);
            save.PassedGifts.RemoveAll(s => s.Id == picked.Id);
            var remaining = Eligible(Player, save.BattleChoices);
            if (!Light && ending == "CLEAN" && remaining.Length > 0)
            {
                var extra = await RelicSelectCmd.FromChooseARelicScreen(Player, remaining);
                if (extra != null)
                {
                    await RelicCmd.Obtain(extra, Player);
                    save.PassedGifts.RemoveAll(s => s.Id == extra.Id);
                }
            }
            save.BattleChoices.Clear();
            RoomEventProgress.Store(Player);
        }
        Finish(ending);
    }
}

internal static class RoomEventBattle
{
    internal static string EncounterName(Player player, EncounterModel encounter)
    {
        if (encounter.Title.Exists())
            return encounter.Title.GetFormattedText();

        var preview = encounter.ToMutable();
        preview.GenerateMonstersWithSlots(player.RunState);
        var names = preview.MonstersWithSlots.Select(slot => slot.Item1)
            .GroupBy(monster => monster.Id)
            .Where(group => group.First().Title.Exists())
            .Select(group => group.Count() == 1 ? group.First().Title.GetFormattedText()
                : $"{group.First().Title.GetFormattedText()} ×{group.Count()}")
            .ToArray();
        return names.Length > 0 ? string.Join("、", names) :
            RoomEventProgress.Text("BAN_ONE", encounter.RoomType == RoomType.Elite ? "ELITE" : "REGULAR")
                .GetFormattedText();
    }

    internal static Rng SharedRng(Player player, string key) =>
        new(player.RunState.Rng.Seed, $"PippiRoom/{key}/{player.RunState.CurrentActIndex}/{player.RunState.CurrentMapCoord}");

    internal static T? Get<T>(IRunState run, Player? player = null) where T : RoomEvent
    {
        if (run.CurrentRoom is not CombatRoom { ParentEventId: { } parent })
            return null;
        return RunManager.Instance.EventSynchronizer?.Events.OfType<T>()
            .FirstOrDefault(e => e.Id == parent && (player == null || e.Owner == player));
    }

    internal static async Task AfterBattle(Player player, CombatRoom room, RoomCombatHooks runtime)
    {
        var save = RoomEventProgress.Get(player);
        save.BattleChoices.Clear();
        bool light = LightMode.For(player);
        if (Get<BanOne>(player.RunState, player) is { } ban)
        {
            save.BattleEventResult = light ? "BAN_LIGHT" : "BAN_NORMAL";
            if (!save.LastTrialOnlyGold)
            {
                if (light)
                {
                    save.BattleChoices.AddRange(ban.FightRewards.Select(r => r.ToMutable().ToSerializable()));
                    room.AddExtraReward(player, new BanRelicReward(player));
                }
                else
                    AddRelics(player, room, ban.FightRewards);
            }
        }
        else if (Get<CutVersion>(player.RunState, player) is { } cut)
        {
            int extras = 0;
            if (cut.Short)
            {
                save.BattleEventResult = runtime.CutTimedOut
                    ? light ? "LIGHT_TIMEOUT" : "NORMAL_LATE_WIN" : light ? "RANKED_WIN" : "SHORT_WIN";
                extras = runtime.CutTimedOut ? 0 : 1;
            }
            else
            {
                save.BattleEventResult = light ? "LIGHT_FULL" : "NORMAL_FULL";
                extras = light ? 0 : 2;
            }
            if (extras > 0 && !save.LastTrialOnlyGold)
                AddRelics(player, room, RoomRelics.Roll(player, player.PlayerRng.Rewards, RelicRarity.Rare, extras));
        }
        else if (Get<FcWager>(player.RunState, player) != null)
        {
            if (light && room.Encounter is WagerEncounter)
            {
                bool timed = save.TimedWager;
                save.TimedWager = false;
                bool cleared = timed ? room.CombatState.RoundNumber <= 3 : !runtime.State(player).LostHp;
                save.BattleEventResult = cleared ? timed ? "S_LIGHT" : "FC_LIGHT" : "LOST_BET";
                if (cleared)
                {
                    await CreatureCmd.GainMaxHp(player.Creature, timed ? 6 : 12);
                    save.BattleChoices.AddRange(WagerGifts.Roll(player, timed).Select(r => r.ToSerializable()));
                }
                return;
            }
            if (save.TimedWager)
            {
                save.TimedWager = false;
                bool won = room.CombatState.RoundNumber <= 3;
                save.BattleEventResult = !won ? "S_LATE" : light ? "S_LIGHT" : "S_NORMAL";
                if (won)
                {
                    await CreatureCmd.GainMaxHp(player.Creature, 6);
                    save.BattleChoices.AddRange(FcWager.Eligible(player, save.PassedGifts).Select(r => r.ToSerializable()));
                }
                return;
            }
            bool clean = !runtime.State(player).LostHp;
            save.BattleEventResult = clean ? "CLEAN" : light ? "LIGHT_HURT" : "NORMAL_HURT";
            if (clean)
                await CreatureCmd.GainMaxHp(player.Creature, light ? 12 : 18);
            if (clean || !light)
                save.BattleChoices.AddRange(FcWager.Eligible(player, save.PassedGifts).Select(r => r.ToSerializable()));
        }
    }

    private static void AddRelics(Player player, CombatRoom room, IEnumerable<RelicModel> relics)
    {
        foreach (var relic in relics)
        {
            player.RelicGrabBag.Remove(relic);
            player.RunState.SharedRelicGrabBag.Remove(relic);
            room.AddExtraReward(player, new RelicReward(relic.ToMutable(), player, player.PlayerRng.Rewards));
        }
    }

    internal static bool ModifyRewards(Player player, CombatRoom room, List<Reward> rewards, RoomEventSave save)
    {
        if (room.Encounter is SectionEncounter || save.BattleEventResult == "LIGHT_TIMEOUT" ||
            save.BattleEventResult == "CLEAN" && LightMode.For(player) && !save.LastTrialOnlyGold)
        {
            bool hadRewards = rewards.Count > 0;
            rewards.Clear();
            return hadRewards;
        }
        if (save.LastTrialOnlyGold)
            return rewards.RemoveAll(reward => reward is not GoldReward) > 0;
        return save.BattleEventResult is "BAN_LIGHT" or "BAN_LIGHT_TAKEN" &&
            rewards.RemoveAll(reward => reward is RelicReward) > 0;
    }

    [HarmonyPatch(typeof(RewardsSet), nameof(RewardsSet.GenerateWithoutOffering))]
    private static class BeforeRewards
    {
        private static void Prefix(RewardsSet __instance, bool ____isGenerated)
        {
            if (____isGenerated || __instance.Room is not CombatRoom room)
                return;
            var player = __instance.Player;
            var save = RoomEventProgress.Get(player);
            if (save.LastBattle != RoomEventProgress.Stamp(player.RunState, room))
                return;
            if (save.BattleEventResult == "BAN_LIGHT" && !save.LastTrialOnlyGold &&
                save.BattleChoices.Count > 0 && !__instance.Rewards.Any(reward => reward is BanRelicReward))
            {
                var reward = new BanRelicReward(player);
                room.AddExtraReward(player, reward);
                __instance.Rewards.Add(reward);
            }
            // Unshown relics must stay in the relic grab bags.
            ModifyRewards(player, room, __instance.Rewards, save);
        }
    }

    [HarmonyPatch(typeof(EventSynchronizer), "ChooseOrFinish")]
    private static class ObserveAncient
    {
        private static void Prefix(EventModel eventModel, EventOption option,
            out SerializableRelic[]? __state)
        {
            __state = eventModel is AncientEventModel && eventModel.Owner?.RunState.CurrentActIndex == 2 &&
                option.Relic != null ? eventModel.CurrentOptions
                .Where(o => o != option && o.Relic != null && !o.IsLocked)
                .Select(o => o.Relic!.ToSerializable()).ToArray() : null;
        }

        private static void Postfix(EventModel eventModel, SerializableRelic[]? __state, ref Task __result)
        {
            if (__state != null && eventModel.Owner is { } player)
                __result = SaveGifts(eventModel, player, __state, __result);
        }

        private static async Task SaveGifts(EventModel room, Player player, SerializableRelic[] gifts, Task chosen)
        {
            await chosen;
            if (!room.IsFinished)
                return;
            RoomEventProgress.Get(player).PassedGifts = gifts.ToList();
            RoomEventProgress.Store(player);
        }
    }
}
