using BaseLib.Utils;
using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using Pippi.PippiCode.Relics;
using Pippi.PippiCode.Powers;
using Pippi.PippiCode.Progression;

namespace Pippi.PippiCode.Character;

internal sealed class PippiFight
{
    private static readonly SpireField<ICombatState, Dictionary<Player, PippiFight>> Fights =
        new(() => []);

    private int _combo;
    public int Combo
    {
        get => _combo;
        set
        {
            _combo = Math.Clamp(value, 0, ComboPower.MaximumCombo);
            HighestCombo = Math.Max(HighestCombo, _combo);
        }
    }
    internal int HighestCombo { get; private set; }
    public int HealthLost { get; private set; }
    // Light injuries are not payments and never count for refunds.
    internal int ComboSpent { get; private set; }
    internal bool ComboStrengthUnlocked { get; set; }
    internal bool FullComboUnlocked { get; set; }
    private readonly HashSet<CardModel> _upgradedPerfect = [];
    private int _gradePpBonus;
    private int _cardPp;
    internal int BpFiftyPp { get; private set; }
    internal int ComposurePp { get; private set; }
    private bool _farmTicket;
    private int _restDiscount;
    private bool _scored;
    private readonly List<CardModel> _perfectRewards = [];
    private decimal _ppMultiplier = 1;
    internal bool SilverGrade { get; set; }

    internal void EnablePerfectReward(CardModel card)
    {
        var source = PippiBalance.OriginalCard(card);
        _perfectRewards.Add(source);
        if (LightMode.For(card.Owner) && card.IsUpgraded) _upgradedPerfect.Add(source);
    }
    internal void WithdrawPerfectReward(CardModel card)
    {
        var source = PippiBalance.OriginalCard(card);
        if (_scored || !_perfectRewards.Remove(source)) return;
        _upgradedPerfect.Remove(source);
        PippiEconomyClaims.CancelPending(card, "Perfect");
    }

    internal bool Scored => _scored;
    private const decimal SilverPpMultiplier = 1.05m;
    private decimal SilverBonus(string grade) => grade is "SSH" or "SH" ? SilverPpMultiplier : 1m;

    // Preview reads only the grade-table payout; no card/drop/contract RNG or settlement.
    internal PpResult PreviewBase(Player player, CombatRoom room, int round)
    {
        var result = PpResult.FromVictory(room.RoomType, round, HealthLost, true);
        string grade = SilverGrade && result.Grade is "SS" or "S" ? result.Grade + "H" : result.Grade;
        decimal points = result.Points * (Ancients.DanTrial.IsRematch(player, room) ? 2m : 1m) * SilverBonus(grade);
        return new(grade, (int)Math.Floor(points));
    }

    internal bool HasPpMultiplier => _ppMultiplier > 1;

    internal void MultiplyPp(decimal multiplier, bool light) => _ppMultiplier = Math.Min(int.MaxValue,
        light ? _ppMultiplier + multiplier - 1 : _ppMultiplier * multiplier);
    internal bool RecordBonusPp(int points)
    {
        if (points <= 0)
            return false;
        _gradePpBonus += points;
        return true;
    }

    public void AddCardPp(int points) => _cardPp += points;

    internal void AddPowerPp(PowerStyle source, int points)
    {
        AddCardPp(points);
        if (source == PowerStyle.BpFifty)
            BpFiftyPp += points;
        if (source == PowerStyle.Composure)
            ComposurePp += points;
    }

    internal bool CanStillPerfect(Player player, int round)
    {
        if (_perfectRewards.Count == 0 || player.RunState.CurrentRoom is not CombatRoom room)
            return false;
        bool light = LightMode.For(player);
        string grade = PpResult.FromVictory(room.RoomType, round, HealthLost, light).Grade;
        return grade is "SS" or "SSH";
    }

    internal void AddFarmPp(int points)
    {
        AddCardPp(points);
        _farmTicket |= points > 0;
    }

    internal async Task<int> LoseCombo(Creature creature, int amount)
    {
        int lost = Math.Clamp(amount, 0, Combo);
        if (lost <= 0)
            return 0;
        Combo -= lost;
        if (creature.Player?.PlayerCombatState is { } state && !LightMode.For(creature.Player))
            PippiTurnBonuses.For(state).RefundableCombo += lost;
        ComboSpent = (int)Math.Min(int.MaxValue, (long)ComboSpent + lost);
        creature.GetPower<ComboPower>()?.NotifyComboChanged(-lost);
        await ComboDividendPower.Lost(creature, lost);
        return lost;
    }

    internal Task ApplyInjury(Creature creature, int hpLost)
    {
        if (creature.Player?.PlayerCombatState == null || !LightMode.For(creature.Player) ||
            Peppy.Active(creature.Player) || Combo == 0)
            return Task.CompletedTask;
        if (creature.ActivePower<GripTapePower>() is { } tape)
            return tape.PreventComboLoss();
        int next = (int)Math.Max(0, Combo - 5L * hpLost);
        int change = next - Combo;
        Combo = next;
        if (change != 0)
            creature.GetPower<ComboPower>()?.NotifyComboChanged(change);
        return ComboDividendPower.Lost(creature, -change);
    }
    internal int RestDiscount => _restDiscount;

    public void BankRestDiscount(int amount) => _restDiscount = Math.Max(_restDiscount, amount);

    public static void RefreshHandCosts(Player player)
    {
        if (player.PlayerCombatState is not { } combat)
            return;

        foreach (var card in combat.Hand.Cards)
            card.InvokeEnergyCostChanged();
        if (LightMode.For(player)) ChartRules.For(player).RefreshLightPreviews();
        else ChartRules.For(player).RefreshNormalPreviews();
    }

    // These base-game rooms either omit Slots or declare the summoner first.
    // The order here follows the room markers. The multiplayer regression
    // checks this table against the installed encounter scenes.
    private static readonly Dictionary<string, string[]> RoomSlots = new(StringComparer.Ordinal)
    {
        ["PHROG_PARASITE_ELITE"] = ["wriggler1", "wriggler2", "phrog", "wriggler3", "wriggler4"],
        ["LIVING_FOG_NORMAL"] = ["bomb1", "bomb2", "livingFog", "bomb3", "bomb4", "bomb5"],
        ["GREMLIN_MERC_NORMAL"] = ["merc", "sneaky", "fat"],
        ["BOWLBUGS_NORMAL"] = ["first", "middle", "last"],
        ["BOWLBUGS_WEAK"] = ["odd", "even"],
        ["SLUMBERING_BEETLE_NORMAL"] = ["first", "second", "third"],
        ["KNIGHTS_ELITE"] = ["first", "second", "third"]
    };

    internal static IReadOnlyList<string>? SlotOrder(EncounterModel? encounter) =>
        encounter != null && RoomSlots.TryGetValue(encounter.Id.Entry, out var slots) ? slots : encounter?.Slots;

    internal static IEnumerable<Creature> EnemiesFromLeft(ICombatState combat)
    {
        var enemies = combat.HittableEnemies;
        if (combat.Players.Count > 1)
        {
            // Never aim using a peer's animated node positions. Free layouts
            // use the combat list, including its synchronized summon order.
            var slots = SlotOrder(combat.Encounter);
            if (slots is not { Count: > 0 }) return enemies;
            return enemies.OrderBy(enemy =>
            {
                for (int i = 0; i < slots.Count; i++)
                    if (slots[i] == enemy.SlotName) return i;
                return slots.Count;
            });
        }
        return NCombatRoom.Instance is { } room
            ? enemies.OrderBy(enemy => room.GetCreatureNode(enemy)?.GlobalPosition.X ?? float.MaxValue)
            : enemies;
    }

    public static void Start(ICombatState combatState)
    {
        foreach (var player in combatState.Players)
        {
            if (player.Character is Pippi)
                Fights[combatState]!.TryAdd(player, new PippiFight());
        }
    }

    public static PippiFight? For(Creature creature)
    {
        return creature.Player is { Character: Pippi } player && creature.CombatState is { } state
            ? Fights[state]!.GetValueOrDefault(player)
            : null;
    }

    [HarmonyPatch(typeof(Creature), nameof(Creature.CurrentHp), MethodType.Setter)]
    private static class RecordHealthLoss
    {
        private static void Prefix(Creature __instance, out int __state) => __state = __instance.CurrentHp;

        private static void Postfix(Creature __instance, int __state)
        {
            int loss = __state - __instance.CurrentHp;
            if (loss > 0 && __instance.Player != null) Act4.PpyBanter.For(__instance)?.LostHp();
            if (loss <= 0 || For(__instance) is not { } fight || fight._scored)
                return;

            fight.HealthLost += loss;
            PippiPowerDisplay.Refresh(__instance);
            // Combo loss is handled by the HP-change hook, including paid life.
            if (__instance.ActivePower<SuddenDeathModPower>() is { } suddenDeath)
            {
                PippiPowerDisplay.Signal(__instance, PowerStyle.SuddenDeath, PowerBeat.Spent);
                _ = TaskHelper.RunSafely(PowerCmd.Remove(suddenDeath));
            }
        }
    }

    [HarmonyPatch(typeof(Hook), nameof(Hook.AfterCombatVictory))]
    private static class AwardPp
    {
        private static void Prefix(ICombatState? combatState, CombatRoom room,
            out List<(Player Player, List<CardModel> Sources, HashSet<CardModel> Upgrades)> __state)
        {
            __state = [];
            if (combatState is null || room.Encounter is global::Pippi.PippiCode.Progression.Events.SectionEncounter ||
                global::Pippi.PippiCode.Progression.Events.RoomEventProgress.ForCombat(room.CombatState).CutTimedOut &&
                combatState.Players.Any(LightMode.For))
                return;
            var fights = Fights[combatState]!;
            foreach (var player in combatState.Players)
            {
                // Native order: victory hooks, then MarkPreFinished, then save wallet
                // AND the finished room together. A loaded finished room reopens
                // rewards and never represents another win. Each rematch has a new room.
                bool light = LightMode.For(player);
                bool auto = PpWallet.AutoFor(player);
                if (auto && !PpWallet.TryStartSettlement(player, room)) continue;
                int zenith = PpWallet.ZenithVictoryPp(player, room.RoomType);
                if (!fights.TryGetValue(player, out var fight))
                {
                    if (zenith > 0)
                    {
                        var reward = new PpCombatReward(player, new PpResult("Blue Zenith", zenith),
                            powerStamps: [PowerStyle.BlueZenith]);
                        if (auto) reward.AutoClaim(room); else room.AddExtraReward(player, reward);
                    }
                    continue;
                }
                if (fight._scored)
                    continue;

                fight._scored = true;
                if (light && fight.HealthLost == 0 && Ancients.LightHandLimit.Enabled(player) &&
                    player.GetRelic<Ancients.JudgmentLine>() is { IsMelted: false } line)
                {
                    line.Flash();
                    PpWallet.Grant(player, 50);
                }
                var result = PpResult.FromVictory(room.RoomType, combatState.RoundNumber, fight.HealthLost, light);
                int gradeBonus = result.Points > 0 ? fight._gradePpBonus : 0;
                int bonus = fight._cardPp + zenith + gradeBonus;
                var grade = fight.SilverGrade && result.Grade is "SS" or "S" ? result.Grade + "H" : result.Grade;
                if (grade is "SS" or "SSH" && fight._perfectRewards.Count > 0)
                    __state.Add((player, fight._perfectRewards, fight._upgradedPerfect));
                PpWallet.BankCoupons(player, 0, fight._restDiscount);
                decimal graded = result.Points * fight.SilverBonus(grade);
                int points = (int)Math.Min(int.MaxValue, Math.Floor(light
                    ? graded * (Ancients.DanTrial.IsRematch(player, room) ? 2m : 1m) * fight._ppMultiplier + bonus
                    : (result.Points + (decimal)bonus) * fight._ppMultiplier));
                var payout = new PpResult(grade, points);
                if (light)
                    global::Pippi.PippiCode.Progression.Events.PersonalBest.Record(player, room, payout, fight.HealthLost);
                if (payout.Points > 0)
                {
                    var stamps = new List<PowerStyle>(4);
                    if (fight.BpFiftyPp > 0) stamps.Add(PowerStyle.BpFifty);
                    if (fight.ComposurePp > 0) stamps.Add(PowerStyle.Composure);
                    if (zenith > 0) stamps.Add(PowerStyle.BlueZenith);
                    if (points > (long)result.Points + bonus) stamps.Add(PowerStyle.Supporter);
                    var reward = new PpCombatReward(player, payout, fight._farmTicket, gradeBonus > 0,
                        false, stamps.ToArray());
                    if (auto) reward.AutoClaim(room); else room.AddExtraReward(player, reward);
                }
                else
                    PpWallet.Award(player, payout);
            }
        }

        private static void Postfix(ref Task __result, List<(Player Player, List<CardModel> Sources, HashSet<CardModel> Upgrades)> __state)
        {
            if (__state.Count > 0)
                __result = ChooseRemovals(__result, __state);
        }

        private static async Task ChooseRemovals(Task victory, IEnumerable<(Player Player, List<CardModel> Sources, HashSet<CardModel> Upgrades)> winners)
        {
            await victory;
            foreach (var (player, sources, upgrades) in winners)
            {
                PippiPowerDisplay.PerfectReward(player);
                foreach (var source in sources)
                {
                    bool CanRemove(CardModel card) => !sources.Contains(card) && card.IsRemovable;
                    bool upgraded = LightMode.For(player) && upgrades.Contains(source);
                    int count = Math.Min(upgraded ? 3 : 2, player.Deck.Cards.Count(CanRemove));
                    if (count > 0)
                    {
                        var prefs = new CardSelectorPrefs(CardSelectorPrefs.RemoveSelectionPrompt, count);
                        var cards = (await CardSelectCmd.FromDeckForRemoval(player, prefs, CanRemove)).ToList();
                        await CardPileCmd.RemoveFromDeck(cards);
                    }
                    if (!LightMode.For(player) && player.Deck.Cards.Contains(source))
                        await CardPileCmd.RemoveFromDeck(source);
                }
            }
        }
    }
}
