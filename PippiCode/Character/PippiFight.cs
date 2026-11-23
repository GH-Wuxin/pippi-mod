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
    public int HealthLost { get; private set; }
    // Spending Combo is separate from injury: neither Peppy nor the injury floor refunds a payment.
    internal int ComboSpent { get; private set; }
    internal bool FullComboUnlocked { get; set; }
    internal bool FullComboRewardClaimed { get; set; }
    private int _gradePpBonus;
    private int _cardPp;
    private int _shopRefund;
    private int _restDiscount;
    private bool _scored;
    private bool _perfectReward;
    private int _scoreV2Multiplier;
    internal bool SilverGrade { get; set; }

    internal void EnablePerfectReward() => _perfectReward = true;
    internal void RecordScoreV2(int multiplier) => _scoreV2Multiplier = Math.Max(_scoreV2Multiplier, multiplier);

    public void RecordBonusPp(int points) => _gradePpBonus = Math.Max(_gradePpBonus, points);

    public void AddCardPp(int points) => _cardPp += points;

    internal Task<int> LoseCombo(Creature creature, int amount)
    {
        int lost = Math.Clamp(amount, 0, Combo);
        if (lost <= 0)
            return Task.FromResult(0);
        Combo -= lost;
        ComboSpent = (int)Math.Min(int.MaxValue, (long)ComboSpent + lost);
        creature.GetPower<ComboPower>()?.NotifyComboChanged(-lost);
        return Task.FromResult(lost);
    }

    internal void ApplyInjury(Creature creature)
    {
        if (creature.Player?.PlayerCombatState is not { } combat)
            return;
        var turn = PippiTurnBonuses.For(combat);
        if (turn.InjuryComboPenaltyUsed)
            return;
        // Reserve before notifications: a multi-hit and status damage share this entire turn cycle.
        turn.InjuryComboPenaltyUsed = true;
        if (Peppy.Active(creature.Player))
            return;
        bool protectedByLazer = creature.Player.GetRelic<Lazer>() is { IsMelted: false };
        if (protectedByLazer)
            creature.Player.GetRelic<Lazer>()!.Flash();
        int next = PippiBalanceRules.ComboAfterInjury(Combo, HighestCombo, protectedByLazer);
        int change = next - Combo;
        Combo = next;
        if (change != 0)
            creature.GetPower<ComboPower>()?.NotifyComboChanged(change);
    }
    public void BankShopRefund(int cap) => _shopRefund = Math.Max(_shopRefund, cap);
    public void BankRestDiscount(int amount) => _restDiscount = Math.Max(_restDiscount, amount);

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
            // Source-aware injury handling runs in ComboPower.AfterDamageGiven. A raw HP setter
            // cannot distinguish a paid HP cost from an enemy hit or a status card.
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
