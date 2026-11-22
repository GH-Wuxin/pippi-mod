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

    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;
    public override string CustomPackedIconPath => $"{MainFile.ResPath}/images/ui/bpm.tres";
    public override string CustomBigIconPath => CustomPackedIconPath;

    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DynamicVar("Step", MilestoneInterval), new DynamicVar("Drain200", 25), new DynamicVar("Drain300", 50)];

    private int Step => Owner.Player?.GetRelic<TabletStylus>() is { IsMelted: false } ? TabletStylus.MilestoneInterval : MilestoneInterval;

    private int DrainReduction =>
        (Owner.Player?.GetRelic<DrawingTablet>() is { IsMelted: false } tablet ? tablet.BpmCostReduction : 0) +
        (Owner.Player?.GetRelic<Headphones>() is { IsMelted: false } ? Headphones.DrainReduction : 0);

    protected override object InitInternalData() => new CombatData();

    public override Task AfterApplied(Creature? applier, CardModel? cardSource)
    {
        return UpdateBpm(new ThrowingPlayerChoiceContext(), cardSource);
    }

    public override Task AfterPowerAmountChanged(PlayerChoiceContext choiceContext, PowerModel power,
        decimal amount, Creature? applier, CardModel? cardSource)
    {
        return power == this ? UpdateBpm(choiceContext, cardSource) : Task.CompletedTask;
    }

    internal decimal ApplyEnergyBenefit(decimal cost)
    {
        if (cost <= 0)
            return cost;
        if (Amount >= FreeCardThreshold)
            return 0;
        return Amount >= DiscountThreshold ? Math.Max(0, cost - 1) : cost;
    }

    public override bool TryModifyEnergyCostInCombatLate(CardModel card, decimal originalCost, out decimal modifiedCost)
    {
        modifiedCost = card.Owner == Owner.Player ? ApplyEnergyBenefit(originalCost) : originalCost;
        return modifiedCost != originalCost;
    }

    public override async Task BeforeCardPlayed(CardPlay cardPlay)
    {
        if (cardPlay.Player != Owner.Player || !cardPlay.IsFirstInSeries || Amount < DiscountThreshold)
            return;

        int drain = Peppy.Active(Owner.Player) ? 0 : Math.Max(0, (Amount >= FreeCardThreshold ? 50 : 25) - DrainReduction);
        GetInternalData<CombatData>().DrainByPlay[cardPlay] = (drain, Amount < FreeCardThreshold);
        if (Amount >= FreeCardThreshold)
            await CreatureCmd.GainBlock(Owner, 8, ValueProp.Unpowered, cardPlay, fast: true);
    }

    public override async Task AfterCardPlayedLate(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (!GetInternalData<CombatData>().DrainByPlay.Remove(cardPlay, out var play) || play.Amount <= 0 ||
            (play.BelowFreeThreshold && Owner.GetPower<VibroPower>() is not null))
            return;

        int before = Amount;
        await PowerCmd.ModifyAmount(choiceContext, this, -play.Amount, Owner, cardPlay.Card, silent: true);
        int after = Amount;
        if (after >= before)
            return;
        foreach (var slider in Owner.GetPowerInstances<RestSliderPower>().ToArray())
            await slider.OnPlayDrain(choiceContext, cardPlay, before, after);
    }

    private async Task UpdateBpm(PlayerChoiceContext choiceContext, CardModel? cardSource)
    {
        if (Owner.Player is { } player)
            PippiFight.RefreshHandCosts(player);

        if (Owner.CombatState is not { } combat)
            return;
        var awarded = AwardedMilestones[combat]!;
        DynamicVars["Step"].BaseValue = Step;
        DynamicVars["Drain200"].BaseValue = Peppy.Active(Owner.Player) ? 0 : Math.Max(0, 25 - DrainReduction);
        DynamicVars["Drain300"].BaseValue = Peppy.Active(Owner.Player) ? 0 : Math.Max(0, 50 - DrainReduction);
        int reached = (Amount - StartingBpm) / Step;
        int newMilestones = reached - awarded.GetValueOrDefault(Owner);
        if (newMilestones <= 0)
            return;

        awarded[Owner] = reached;
        for (int step = 0; step < newMilestones; step++)
        {
            if (combat.RunState.Rng.Niche.NextBool())
                await PowerCmd.Apply<StrengthPower>(choiceContext, Owner, 1, Owner, cardSource);
            else
                await PowerCmd.Apply<DexterityPower>(choiceContext, Owner, 1, Owner, cardSource);
        }
    }

    private sealed class CombatData
    {
        public Dictionary<CardPlay, (int Amount, bool BelowFreeThreshold)> DrainByPlay { get; } =
            new(ReferenceEqualityComparer.Instance);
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
            else if (__result < 0)
                __result = Math.Max(__result, MinimumOnLoss(target, current) - current);
        }
    }

    [HarmonyPatch(typeof(PowerModel), nameof(PowerModel.SetAmount))]
    private static class LimitDirectAssignment
    {
        private static void Prefix(PowerModel __instance, ref int amount)
        {
            if (__instance is BpmPower bpm)
                amount = amount < bpm.Amount ? Math.Max(amount, MinimumOnLoss(bpm.Owner, bpm.Amount)) : Math.Min(amount, MaximumBpm);
        }
    }

    private static int MinimumOnLoss(Creature owner, int current) => Peppy.Active(owner.Player) ? current :
        owner.HasPower<FreedomDivePower>() ? Math.Min(current, FreedomDivePower.Floor) : 0;

    [HarmonyPatch(typeof(PowerCmd), nameof(PowerCmd.Remove), [typeof(PowerModel)])]
    private static class ProtectAgainstRemoval
    {
        private static bool Prefix(PowerModel power, ref Task __result)
        {
            if (power is not (BpmPower or ComboPower) || power.Owner is not { IsAlive: true, CombatState: not null } owner ||
                CombatManager.Instance.IsOverOrEnding)
                return true;
            if (Peppy.Active(owner.Player))
            {
                __result = Task.CompletedTask;
                return false;
            }
            if (power is not BpmPower || !owner.HasPower<FreedomDivePower>())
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
