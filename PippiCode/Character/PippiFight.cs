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
            _combo = value;
            HighestCombo = Math.Max(HighestCombo, value);
        }
    }
    internal int HighestCombo { get; private set; }
    internal Dictionary<CardModel, int> ReworkXCosts { get; } = new(ReferenceEqualityComparer.Instance);
    public int DamageRevision { get; private set; }
    public int HealthLost { get; private set; }
    public int DiscountProgress { get; set; }
    public bool NextCardDiscounted => Combo is >= ComboPower.DiscountThreshold and < ComboPower.FullComboThreshold
        && DiscountProgress >= (Combo >= ComboPower.FasterDiscountThreshold ? 1 : 2);
    public Dictionary<CardPlay, (int DamageRevision, bool HadDiscountTier)> Plays { get; } =
        new(ReferenceEqualityComparer.Instance);
    private int _gradePpBonus;
    private int _cardPp;
    private int _shopRefund;
    private int _restDiscount;
    public HashSet<CardModel> FreeXThisTurn { get; } = new(ReferenceEqualityComparer.Instance);
    private bool _scored;
    private bool _perfectReward;
    private int _scoreV2Multiplier;
    internal bool SilverGrade { get; set; }

    internal void EnablePerfectReward() => _perfectReward = true;
    internal void RecordScoreV2(int multiplier) => _scoreV2Multiplier = Math.Max(_scoreV2Multiplier, multiplier);

    public void RecordBonusPp(int points) => _gradePpBonus = Math.Max(_gradePpBonus, points);

    public void AddCardPp(int points) => _cardPp += points;

    internal async Task<int> LoseCombo(Creature creature, int amount)
    {
        int lost = Peppy.Active(creature.Player) ? 0 : Math.Min(Combo, amount);
        if (lost <= 0)
            return 0;
        bool discounted = NextCardDiscounted;
        bool full = Combo >= ComboPower.FullComboThreshold;
        Combo -= lost;
        if (Combo < ComboPower.DiscountThreshold)
            DiscountProgress = 0;
        creature.GetPower<ComboPower>()?.NotifyComboChanged(-lost);
        if (discounted != NextCardDiscounted || full != (Combo >= ComboPower.FullComboThreshold))
            RefreshHandCosts(creature.Player!);
        if (Combo < ComboPower.FullComboThreshold && creature.GetPower<FullComboPower>() is { } power)
            await PowerCmd.Remove(power);
        return lost;
    }
    public void BankShopRefund(int cap) => _shopRefund = Math.Max(_shopRefund, cap);
    public void BankRestDiscount(int amount) => _restDiscount = Math.Max(_restDiscount, amount);

    public decimal ApplyEnergyBenefit(decimal cost)
    {
        if (cost <= 0)
            return cost;
        if (Combo >= ComboPower.FullComboThreshold)
            return 0;
        return NextCardDiscounted ? Math.Max(0, cost - 1) : cost;
    }

    public static void RefreshHandCosts(Player player)
    {
        if (player.PlayerCombatState is not { } combat)
            return;

        foreach (var card in combat.Hand.Cards)
            card.InvokeEnergyCostChanged();
    }

    internal static IEnumerable<Creature> EnemiesFromLeft(ICombatState combat)
    {
        var enemies = combat.HittableEnemies;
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
            if (loss <= 0 || For(__instance) is not { } fight || fight._scored)
                return;

            fight.HealthLost += loss;
            if (!Peppy.Active(__instance.Player))
            {
                int comboLoss = fight.Combo;
                if (__instance.Player!.GetRelic<Lazer>() is { IsMelted: false } lazer)
                {
                    comboLoss = Lazer.ComboLoss;
                    lazer.Flash();
                }
                else
                    fight.DamageRevision++;
                _ = TaskHelper.RunSafely(fight.LoseCombo(__instance, comboLoss));
            }
            if (__instance.GetPower<SuddenDeathModPower>() is { } suddenDeath)
                _ = TaskHelper.RunSafely(PowerCmd.Remove(suddenDeath));
        }
    }

    [HarmonyPatch(typeof(Hook), nameof(Hook.AfterCombatVictory))]
    private static class AwardPp
    {
        private static void Prefix(ICombatState combatState, CombatRoom room, out List<Player> __state)
        {
            __state = [];
            foreach (var (player, fight) in Fights[combatState]!)
            {
                if (fight._scored)
                    continue;

                fight._scored = true;
                var result = PpResult.FromVictory(room.RoomType, combatState.RoundNumber, fight.HealthLost);
                int bonus = fight._cardPp + BeatmapKills.TakePp(combatState, player) + (result.Points > 0 ? fight._gradePpBonus : 0);
                bonus += (Math.Min(5, fight.HighestCombo / 100) * 14 + (fight.HealthLost == 0 ? 30 : 0)) * fight._scoreV2Multiplier;
                if (fight._perfectReward && result.Grade == "SS")
                    __state.Add(player);
                PpWallet.BankCoupons(player, fight._shopRefund, fight._restDiscount);
                var grade = fight.SilverGrade && result.Grade is "SS" or "S" ? result.Grade + "H" : result.Grade;
                var payout = new PpResult(grade, result.Points + bonus);
                if (payout.Points > 0)
                    room.AddExtraReward(player, new PpCombatReward(player, payout));
                else
                    PpWallet.Award(player, payout);
            }
        }

        private static void Postfix(ref Task __result, List<Player> __state)
        {
            if (__state.Count > 0)
                __result = ChooseRemovals(__result, __state);
        }

        private static async Task ChooseRemovals(Task victory, IEnumerable<Player> players)
        {
            await victory;
            foreach (var player in players)
            {
                var prefs = new CardSelectorPrefs(CardSelectorPrefs.RemoveSelectionPrompt, 0, 1) { Cancelable = true };
                var cards = (await CardSelectCmd.FromDeckForRemoval(player, prefs)).ToList();
                if (cards.Count > 0)
                    await CardPileCmd.RemoveFromDeck(cards);
            }
        }
    }
}
