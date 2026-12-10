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
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.Powers;
using Pippi.PippiCode.Character;
using Pippi.PippiCode.Relics;

namespace Pippi.PippiCode.Powers;

public sealed class BpmPower : PippiPower
{
    public const int StartingBpm = 120;
    internal const int MaximumBpm = 1000;
    internal const int LightMaximumBpm = 600;
    private const int MilestoneInterval = 25;
    private enum NextCardDiscount { None, Reduced, DoubleReduction, Free }
    internal static int Cap(Creature? owner) => LightMode.For(owner?.Player) ? LightMaximumBpm : MaximumBpm;

    private static readonly SpireField<ICombatState, Dictionary<Creature, int>> AwardedMilestones = new(() => []);
    private static readonly SpireField<PlayerCombatState, NextCardDiscount> PendingDiscount = new(() => NextCardDiscount.None);
    private static readonly SpireField<CardPlay, int> PendingBpmCost = new(() => 0);

    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;
    public override string CustomPackedIconPath => $"{MainFile.ResPath}/images/ui/bpm.tres";
    public override string CustomBigIconPath => CustomPackedIconPath;

    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DynamicVar("Step", MilestoneInterval), new DynamicVar("Drain200", PippiBalanceRules.BpmCost200),
         new DynamicVar("Drain300", PippiBalanceRules.BpmCost300)];

    protected override IEnumerable<IHoverTip> ExtraHoverTips
    {
        get
        {
            if (!IsMutable || Owner?.Player is not { } player || !LightMode.For(player)) yield break;
            var text = new LocString("gameplay_ui", "PIPPI_LIGHT_TEMPO.description");
            text.Add("Step", Step);
            yield return new HoverTip(new LocString("gameplay_ui", "PIPPI_LIGHT_TEMPO.title"), text, null);
        }
    }

    protected override string SmartDescriptionLocKey
    {
        get
        {
            if (IsMutable && Owner?.Player is { } player)
            {
                DynamicVars["Step"].BaseValue = Step;
                DynamicVars["Drain200"].BaseValue = PippiBalanceRules.BpmPlayCost(
                    PippiBalanceRules.BpmDiscountThreshold, DrainReduction, Peppy.Active(player));
                DynamicVars["Drain300"].BaseValue = LightMode.For(player)
                    ? Peppy.Active(player) ? 0 : Math.Max(0, 30 - DrainReduction)
                    : PippiBalanceRules.BpmPlayCost(PippiBalanceRules.BpmFreeThreshold, DrainReduction, Peppy.Active(player));
                if (LightMode.For(player) && player.PlayerCombatState is { } state)
                {
                    if (PendingDiscount[state] == NextCardDiscount.Reduced) return Id.Entry + ".pending200.light";
                    if (PendingDiscount[state] == NextCardDiscount.DoubleReduction) return Id.Entry + ".pending300.light";
                }
            }
            return base.SmartDescriptionLocKey;
        }
    }

    private int Step => LightMode.For(Owner.Player)
        ? Owner.Player?.GetRelic<TabletStylus>() is { IsMelted: false } ? 50 : 60
        : MilestoneInterval;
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
        if (cost <= 0 || Owner.Player?.PlayerCombatState is not { } combat)
            return cost;
        var pending = PendingDiscount[combat];
        if (LightMode.For(Owner.Player) && PippiTurnBonuses.For(combat).LightBpmTriggers == 0)
            return cost;
        return pending switch
        {
            NextCardDiscount.Free => 0,
            NextCardDiscount.DoubleReduction => Math.Max(0, cost - 2),
            NextCardDiscount.Reduced => Math.Max(0, cost - 1),
            _ => cost
        };
    }

    public override bool TryModifyEnergyCostInCombatLate(CardModel card, decimal originalCost, out decimal modifiedCost)
    {
        modifiedCost = card.Owner == Owner.Player ? ApplyEnergyBenefit(originalCost) : originalCost;
        return modifiedCost != originalCost;
    }

    public override Task BeforeCardPlayed(CardPlay cardPlay)
    {
        if (cardPlay.Player != Owner.Player || !PippiBalance.FirstResolution(cardPlay) ||
            cardPlay.Player.PlayerCombatState is not { } combat)
            return Task.CompletedTask;
        // The game has paid the card's Energy before this hook. The next card always consumes the discount.
        int bpm = Amount;
        if (LightMode.For(cardPlay.Player))
        {
            if (!PippiBalance.IsManual(cardPlay)) return Task.CompletedTask;
            var turn = PippiTurnBonuses.For(combat);
            var pending = turn.LightBpmTriggers > 0 ? PendingDiscount[combat] : NextCardDiscount.None;
            if (pending != NextCardDiscount.None)
            {
                int cost = pending == NextCardDiscount.DoubleReduction ? 30 : 15;
                PendingBpmCost[cardPlay] = Peppy.Active(cardPlay.Player) ? 0 : Math.Max(0, cost - DrainReduction);
                PendingDiscount[combat] = NextCardDiscount.None;
            }
            else if (bpm >= 200 && turn.LightBpmTriggers < (Owner.HasPower<FreedomDivePower>() ? 2 : 1))
            {
                turn.LightBpmTriggers++;
                PendingDiscount[combat] = bpm >= 300 ? NextCardDiscount.DoubleReduction : NextCardDiscount.Reduced;
            }
            else return Task.CompletedTask;
            PippiFight.RefreshHandCosts(cardPlay.Player);
            return Task.CompletedTask;
        }
        var previous = PendingDiscount[combat];
        var next = previous != NextCardDiscount.None ? NextCardDiscount.None : bpm switch
        {
            >= PippiBalanceRules.BpmFreeThreshold => NextCardDiscount.Free,
            >= PippiBalanceRules.BpmDiscountThreshold => NextCardDiscount.Reduced,
            _ => NextCardDiscount.None
        };
        PendingDiscount[combat] = next;
        PendingBpmCost[cardPlay] = PippiBalanceRules.BpmPlayCost(bpm, DrainReduction, Peppy.Active(cardPlay.Player));
        if (next != previous)
            PippiFight.RefreshHandCosts(cardPlay.Player);
        return Task.CompletedTask;
    }

    public override async Task AfterCardPlayedLate(PlayerChoiceContext context, CardPlay play)
    {
        if (play.Player != Owner.Player) return;
        if (PendingBpmCost[play] <= 0)
            return;
        // Lock the tier at play time and let the card resolve before charging its BPM cost.
        int cost = Math.Min(Amount, PendingBpmCost[play]);
        PendingBpmCost[play] = 0;
        if (cost > 0)
        {
            bool hitsFloor = Amount - cost < FreedomDivePower.Floor && Owner.HasPower<FreedomDivePower>();
            await PowerCmd.ModifyAmount(context, this, -cost, Owner, play.Card, silent: true);
            if (hitsFloor)
                PippiPowerDisplay.Signal(Owner, PowerStyle.FreedomDive);
        }
    }

    public override Task AfterSideTurnEnd(PlayerChoiceContext context, CombatSide side, IEnumerable<Creature> participants)
    {
        if (side == CombatSide.Player && Owner.Player is { PlayerCombatState: { } state } player &&
            LightMode.For(player) && PendingDiscount[state] != NextCardDiscount.None)
        {
            PendingDiscount[state] = NextCardDiscount.None;
            PippiFight.RefreshHandCosts(player);
        }
        return Task.CompletedTask;
    }

    private async Task UpdateBpm(PlayerChoiceContext choiceContext, CardModel? cardSource)
    {
        if (Owner.Player is { } player)
        {
            if (LightMode.For(player) && Amount >= 200 && PippiBalance.For(player) is { FirstBpmEnergyGranted: false } data)
            {
                data.FirstBpmEnergyGranted = true;
                await PlayerCmd.GainEnergy(1, player);
            }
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
                __result = Math.Min(__result, Math.Max(0, Cap(target) - current));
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
            amount = Math.Min(amount, Cap(bpm.Owner));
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
        private static void Prefix(Player player, ref decimal count)
        {
            if (!LightMode.For(player) && count > 0 && player.Creature.GetPowerAmount<BpmPower>() >= PippiBalanceRules.BpmFreeThreshold)
                count++;
        }
    }
}
