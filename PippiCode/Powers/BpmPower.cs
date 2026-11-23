using HarmonyLib;
using BaseLib.Utils;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;
using Pippi.PippiCode.Character;
using Pippi.PippiCode.Relics;

namespace Pippi.PippiCode.Powers;

public sealed class BpmPower : PippiPower
{
    public const int StartingBpm = 120;
    internal const int MaximumBpm = 450;
    private const int MilestoneInterval = 30;
    private const int DiscountThreshold = 200;
    private const int FreeCardThreshold = 300;
    private static readonly SpireField<ICombatState, Dictionary<Creature, int>> AwardedMilestones = new(() => []);
    private static readonly SpireField<ICombatState, Dictionary<CardModel, bool>> PaymentReceipts = new(() => []);
    private static int _suppressBenefits;

    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;
    public override string CustomPackedIconPath => $"{MainFile.ResPath}/images/ui/bpm.tres";
    public override string CustomBigIconPath => CustomPackedIconPath;

    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DynamicVar("Step", MilestoneInterval), new DynamicVar("Drain200", 30), new DynamicVar("Drain300", 60),
         new DynamicVar("Peak", 150), new DynamicVar("GrowthTier", 0), new DynamicVar("Discounts", 8),
         new DynamicVar("BlockPlays", 6), new DynamicVar("Draws", 3)];

    protected override string SmartDescriptionLocKey
    {
        get
        {
            if (IsMutable && Owner?.Player?.PlayerCombatState is { } combat)
            {
                var turn = PippiTurnBonuses.For(combat);
                DynamicVars["Peak"].BaseValue = PippiBalance.PeakBpm(Owner.Player);
                DynamicVars["GrowthTier"].BaseValue = PippiBalance.PeakTier(Owner.Player);
                DynamicVars["Discounts"].BaseValue = turn.BpmDiscountsRemaining;
                DynamicVars["BlockPlays"].BaseValue = turn.BpmBlocksRemaining;
                DynamicVars["Draws"].BaseValue = turn.ExtraDrawsRemaining;
                DynamicVars["Step"].BaseValue = Step;
                DynamicVars["Drain200"].BaseValue = Peppy.Active(Owner.Player) ? 0 : Math.Max(0, 30 - DrainReduction);
                DynamicVars["Drain300"].BaseValue = Peppy.Active(Owner.Player) ? 0 : Math.Max(0, 60 - DrainReduction);
            }
            return base.SmartDescriptionLocKey;
        }
    }

    private int Step => Owner.Player?.GetRelic<TabletStylus>() is { IsMelted: false } ? TabletStylus.MilestoneInterval : MilestoneInterval;
    private int DrainReduction =>
        (Owner.Player?.GetRelic<DrawingTablet>() is { IsMelted: false } tablet ? tablet.BpmCostReduction : 0) +
        (Owner.Player?.GetRelic<Headphones>() is { IsMelted: false } ? Headphones.DrainReduction : 0);

    public override Task AfterApplied(Creature? applier, CardModel? cardSource) =>
        UpdateBpm(new ThrowingPlayerChoiceContext(), cardSource);

    public override Task AfterPowerAmountChanged(PlayerChoiceContext choiceContext, PowerModel power,
        decimal amount, Creature? applier, CardModel? cardSource) =>
        power == this ? UpdateBpm(choiceContext, cardSource) : Task.CompletedTask;

    internal decimal ApplyEnergyBenefit(decimal cost)
    {
        if (_suppressBenefits > 0 || cost <= 0 || Owner.Player?.PlayerCombatState is not { } combat ||
            PippiTurnBonuses.For(combat).BpmDiscountsRemaining <= 0)
            return cost;
        return Amount >= FreeCardThreshold ? 0 : Amount >= DiscountThreshold ? Math.Max(0, cost - 1) : cost;
    }

    public override bool TryModifyEnergyCostInCombatLate(CardModel card, decimal originalCost, out decimal modifiedCost)
    {
        modifiedCost = card.Owner == Owner.Player ? ApplyEnergyBenefit(originalCost) : originalCost;
        return modifiedCost != originalCost;
    }

    public override async Task BeforeCardPlayed(CardPlay cardPlay)
    {
        if (cardPlay.Player != Owner.Player || !PippiBalance.IsManual(cardPlay) ||
            Owner.Player?.PlayerCombatState is not { } combat)
            return;
        var turn = PippiTurnBonuses.For(combat);
        if (Owner.CombatState is { } state && PaymentReceipts[state]!.Remove(cardPlay.Card, out bool saved) && saved)
        {
            turn.BpmDiscountsRemaining = Math.Max(0, turn.BpmDiscountsRemaining - 1);
            PippiFight.RefreshHandCosts(cardPlay.Player);
        }
        if (Amount >= FreeCardThreshold && turn.BpmBlocksRemaining > 0)
        {
            turn.BpmBlocksRemaining--;
            await CreatureCmd.GainBlock(Owner, 8, ValueProp.Unpowered, cardPlay, fast: true);
        }
    }

    public override async Task AfterSideTurnEndLate(PlayerChoiceContext choiceContext, CombatSide side,
        IEnumerable<Creature> participants)
    {
        if (side != CombatSide.Player || !participants.Contains(Owner) || Owner.Player?.PlayerCombatState is not { } combat)
            return;
        var turn = PippiTurnBonuses.For(combat);
        if (turn.NaturalDecayApplied)
            return;
        turn.NaturalDecayApplied = true;
        if (Peppy.Active(Owner.Player) || (Amount < FreeCardThreshold && Owner.HasPower<VibroPower>()))
            return;
        int before = Amount;
        int floor = Owner.HasPower<FreedomDivePower>() ? FreedomDivePower.Floor : StartingBpm;
        int after = PippiBalanceRules.BpmAfterNaturalDecay(before, DrainReduction, floor, false);
        if (after >= before)
            return;
        await PowerCmd.ModifyAmount(choiceContext, this, after - before, Owner, null, silent: true);
        if (Amount >= before)
            return;
        foreach (var slider in Owner.GetPowerInstances<RestSliderPower>().ToArray())
            await slider.OnNaturalDecay(choiceContext, before, Amount);
    }

    private async Task UpdateBpm(PlayerChoiceContext choiceContext, CardModel? cardSource)
    {
        if (Owner.Player is { } player)
        {
            PippiBalance.NoteBpmPeak(player, Amount);
            PippiFight.RefreshHandCosts(player);
        }
        if (Owner.CombatState is not { } combat)
            return;
        var awarded = AwardedMilestones[combat]!;
        int reached = Math.Max(0, (Amount - StartingBpm) / Step);
        int old = awarded.GetValueOrDefault(Owner);
        if (reached <= old)
            return;
        // Record the peak first: triggered BPM gains cannot award the same milestone twice.
        awarded[Owner] = reached;
        for (int milestone = old + 1; milestone <= reached; milestone++)
        {
            if ((milestone & 1) == 1)
                await PowerCmd.Apply<DexterityPower>(choiceContext, Owner, 1, Owner, cardSource);
            else
                await PowerCmd.Apply<StrengthPower>(choiceContext, Owner, 1, Owner, cardSource);
        }
    }

    // SpendResources computes the payable amount before calling SpendEnergy. Compare prices here,
    // while the temporary permission is still present. Do not spend a budget merely for a preview,
    // a naturally free card, or an autoplay. BeforeCardPlayed consumes this receipt only for a manual play.
    [HarmonyPatch(typeof(CardModel), "SpendEnergy")]
    private static class RecordPayment
    {
        private static void Prefix(CardModel __instance)
        {
            if (__instance.Owner.Character is not Character.Pippi || __instance.CombatState is not { } combat)
                return;
            int withBpm = __instance.EnergyCost.GetAmountToSpend();
            int withoutBpm;
            _suppressBenefits++;
            try { withoutBpm = __instance.EnergyCost.GetAmountToSpend(); }
            finally { _suppressBenefits--; }
            PaymentReceipts[combat]![__instance] = withBpm < withoutBpm;
        }
    }

    [HarmonyPatch(typeof(Hook), nameof(Hook.ModifyPowerAmountReceived))]
    private static class LimitGain
    {
        [HarmonyPriority(Priority.Last)]
        private static void Postfix(PowerModel canonicalPower, Creature target, ref decimal __result)
        {
            if (canonicalPower is not BpmPower)
                return;
            int current = target.GetPowerAmount<BpmPower>();
            if (__result > 0)
                __result = Math.Min(__result, Math.Max(0, MaximumBpm - current));
            else if (__result < 0 && target.HasPower<FreedomDivePower>())
                __result = Math.Max(__result, Math.Min(current, FreedomDivePower.Floor) - current);
        }
    }

    [HarmonyPatch(typeof(PowerModel), nameof(PowerModel.SetAmount))]
    private static class LimitDirectAssignment
    {
        private static void Prefix(PowerModel __instance, ref int amount)
        {
            if (__instance is not BpmPower bpm)
                return;
            amount = Math.Min(amount, MaximumBpm);
            if (amount < bpm.Amount && bpm.Owner.HasPower<FreedomDivePower>())
                amount = Math.Max(amount, Math.Min(bpm.Amount, FreedomDivePower.Floor));
        }
    }

    [HarmonyPatch(typeof(PowerCmd), nameof(PowerCmd.Remove), [typeof(PowerModel)])]
    private static class ProtectFreedomDive
    {
        private static bool Prefix(PowerModel power, ref Task __result)
        {
            if (power is not BpmPower || power.Owner is not { IsAlive: true, CombatState: not null } owner ||
                CombatManager.Instance.IsOverOrEnding || !owner.HasPower<FreedomDivePower>())
                return true;
            __result = power.Amount <= FreedomDivePower.Floor ? Task.CompletedTask :
                PowerCmd.ModifyAmount(new ThrowingPlayerChoiceContext(), power, FreedomDivePower.Floor - power.Amount, owner, null, silent: true);
            return false;
        }
    }

    [HarmonyPatch(typeof(CardPileCmd), nameof(CardPileCmd.Draw),
        new[] { typeof(PlayerChoiceContext), typeof(decimal), typeof(Player), typeof(bool) })]
    private static class ExtraDraw
    {
        private readonly record struct Reservation(PippiTurnBonuses Turn, decimal BaseCount, int Bonus);

        private static void Prefix(Player player, ref decimal count, out Reservation? __state)
        {
            __state = null;
            if (count <= 0 || player.PlayerCombatState is not { } combat)
                return;
            int bpm = player.Creature.GetPower<BpmPower>()?.Amount ?? 0;
            if (bpm < DiscountThreshold)
                return;

            var turn = PippiTurnBonuses.For(combat);
            int bonus = Math.Min(turn.ExtraDrawsRemaining, bpm >= FreeCardThreshold ? 2 : 1);
            if (bonus == 0)
                return;
            // On-draw hooks can start another draw before the original draw has finished.
            turn.ExtraDrawsRemaining -= bonus;
            __state = new Reservation(turn, decimal.Ceiling(count), bonus);
            count += bonus;
        }

        private static void Postfix(ref Task<IEnumerable<CardModel>> __result, Reservation? __state)
        {
            if (__state is { } reserved)
                __result = Settle(__result, reserved);
        }

        private static async Task<IEnumerable<CardModel>> Settle(Task<IEnumerable<CardModel>> draw, Reservation reserved)
        {
            var drawn = await draw;
            int used = (int)Math.Clamp(drawn.Count() - reserved.BaseCount, 0m, reserved.Bonus);
            reserved.Turn.ExtraDrawsRemaining += reserved.Bonus - used;
            return drawn;
        }
    }
}
