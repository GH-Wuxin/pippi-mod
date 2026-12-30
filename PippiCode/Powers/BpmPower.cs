using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.Powers;
using Pippi.PippiCode.Character;

namespace Pippi.PippiCode.Powers;

public sealed class BpmPower : PippiPower
{
    public const int StartingBpm = 120;
    internal const int MaximumBpm = 1000;
    internal const int LightMaximumBpm = 600;
    internal static int Cap(Creature? owner) => LightMode.For(owner?.Player) ? LightMaximumBpm : MaximumBpm;
    private int _milestones;
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("Credit", 0)];
    protected override string SmartDescriptionLocKey
    {
        get
        {
            if (IsMutable && Owner?.Player != null && !LightMode.For(Owner.Player))
                DynamicVars["Credit"].BaseValue = PippiBalanceRules.AvailableEnergy(Amount,
                    Owner.ActivePower<FreedomDivePower>() != null ? FreedomDivePower.Floor : 0);
            return base.SmartDescriptionLocKey;
        }
    }

    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;
    public override string CustomPackedIconPath => $"{MainFile.ResPath}/images/ui/bpm.tres";
    public override string CustomBigIconPath => CustomPackedIconPath;

    public override Task AfterApplied(Creature? applier, CardModel? cardSource) =>
        UpdateBpm(new ThrowingPlayerChoiceContext(), cardSource);

    public override Task AfterPowerAmountChanged(PlayerChoiceContext choiceContext, PowerModel power,
        decimal amount, Creature? applier, CardModel? cardSource) =>
        power == this ? UpdateBpm(choiceContext, cardSource) : Task.CompletedTask;

    private async Task UpdateBpm(PlayerChoiceContext choiceContext, CardModel? cardSource)
    {
        if (Owner.Player is not { } player) return;
        PippiBalance.NoteBpmPeak(player, Amount);
        Act4.BanchoStats.Record(player, bpm: Amount);
        PippiFight.RefreshHandCosts(player);
        if (Owner.CombatState == null) return;
        if (LightMode.For(player))
        {
            int reached = Amount >= LightMaximumBpm ? 2 : Amount >= 240 ? 1 : 0;
            int old = _milestones;
            if (reached <= old) return;
            _milestones = reached;
            if (old < 1) await PowerCmd.Apply<DexterityPower>(choiceContext, Owner, 1, Owner, cardSource);
            if (reached >= 2) await PowerCmd.Apply<HandSpeedPower>(choiceContext, Owner, 1, Owner, cardSource);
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
            else if (__result < 0 && target.ActivePower<FreedomDivePower>() != null)
                __result = Math.Max(__result, Math.Min(current, FreedomDivePower.Floor) - current);
        }
    }

    // Removing an empty meter would restore the starting BPM on the next gain.
    [HarmonyPatch(typeof(PowerModel), nameof(PowerModel.ShouldRemoveDueToAmount))]
    private static class KeepEmptyMeter
    {
        private static void Postfix(PowerModel __instance, ref bool __result)
        {
            if (__result && __instance is BpmPower { Amount: 0, IsMutable: true } bpm &&
                bpm.Owner?.Player != null &&
                bpm.Owner.IsAlive && !CombatManager.Instance.IsOverOrEnding) __result = false;
        }
    }

    [HarmonyPatch(typeof(PowerModel), nameof(PowerModel.SetAmount))]
    private static class LimitDirectAssignment
    {
        private static void Prefix(PowerModel __instance, ref int amount)
        {
            if (__instance is not BpmPower bpm)
                return;
            amount = Math.Clamp(amount, 0, Cap(bpm.Owner));
            if (amount < bpm.Amount && bpm.Owner.ActivePower<FreedomDivePower>() != null)
                amount = Math.Max(amount, Math.Min(bpm.Amount, FreedomDivePower.Floor));
        }
    }

    [HarmonyPatch(typeof(PowerCmd), nameof(PowerCmd.Remove), [typeof(PowerModel)])]
    private static class ProtectFreedomDive
    {
        private static bool Prefix(PowerModel power, ref Task __result)
        {
            if (power is not BpmPower || power.Owner is not { IsAlive: true, CombatState: not null } owner ||
                CombatManager.Instance.IsOverOrEnding || owner.ActivePower<FreedomDivePower>() == null)
                return true;
            __result = power.Amount <= FreedomDivePower.Floor ? Task.CompletedTask :
                PowerCmd.ModifyAmount(new ThrowingPlayerChoiceContext(), power, FreedomDivePower.Floor - power.Amount, owner, null, silent: true);
            return false;
        }
    }
}
