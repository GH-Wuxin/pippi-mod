using System.Threading;
using HarmonyLib;
using MegaCrit.Sts2.addons.mega_text;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.UI;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Cards;
using Pippi.PippiCode.Powers;
using Pippi.PippiCode.Difficulty;

namespace Pippi.PippiCode.Character;

/// <summary>
/// Native SpendEnergy captures exactly the amount paid. Never replace it with the energy left
/// in the pool: BPM-free X cards have X=0, before explicit native X-value modifiers.
/// </summary>
[HarmonyPatch(typeof(CardEnergyCost), nameof(CardEnergyCost.GetAmountToSpend))]
internal static class PippiEnergyXCost
{
    private static void Postfix(CardEnergyCost __instance, CardModel ____card, ref int __result)
    {
        if (!__instance.CostsX || !____card.IsMutable || ____card.Owner?.Character is not Pippi ||
            ____card.CombatState is not { } combat)
            return;

        decimal cost;
        if (PippiBalance.TryGetNextPlayCost(____card, out _))
        {
            // A deliberately fixed/rerolled price behaves like a normal price. Its
            // affordability query below runs this identical pipeline before payment.
            cost = Hook.ModifyEnergyCostInCombat(combat, ____card, __result);
        }
        else
        {
            // Ordinary native X ignores normal cost modifiers such as Borrowed Time
            // and Tangled. Apply only Pippi's explicitly supported discount and BPM
            // benefits, both of which can only reduce the energy actually available.
            cost = PippiBalance.ApplyNextPlayCost(____card, __result);
            if (____card.Owner.Creature.GetPower<BpmPower>() is { } bpm)
                cost = bpm.ApplyEnergyBenefit(cost);
        }
        __result = Math.Max(0, (int)cost);
    }
}

/// <summary>
/// A temporary fixed price also needs to participate in CanPlay. Native X cards
/// return zero from GetWithModifiers, even though GetAmountToSpend consumes energy;
/// leaving that shortcut in place would let a rerolled X=2 be played with no energy.
/// </summary>
internal static class PippiRerolledXCost
{
    [HarmonyPatch(typeof(CardEnergyCost), nameof(CardEnergyCost.GetWithModifiers))]
    private static class QuoteRerolledPrice
    {
        private static void Postfix(CardEnergyCost __instance, CardModel ____card,
            CostModifiers modifiers, ref int __result)
        {
            if (!__instance.CostsX || !____card.IsMutable || ____card.Owner?.Character is not Pippi ||
                !PippiBalance.TryGetNextPlayCost(____card, out int rolledCost))
                return;

            if (modifiers.HasFlag(CostModifiers.Global) && ____card.CombatState is { } combat)
            {
                // Match GetAmountToSpend exactly, including the temporary permission
                // and any remaining BPM benefit. This is a pure quote: no budget is used.
                int availableEnergy = ____card.Owner.PlayerCombatState?.Energy ?? 0;
                __result = Math.Max(0, (int)Hook.ModifyEnergyCostInCombat(combat, ____card, availableEnergy));
            }
            else if (modifiers.HasFlag(CostModifiers.Local))
            {
                __result = rolledCost;
            }
        }
    }

    [HarmonyPatch(typeof(NCard), "UpdateEnergyCostVisuals")]
    private static class DisplayRerolledPrice
    {
        private static void Postfix(NCard __instance, PileType pileType, MegaLabel ____energyLabel)
        {
            if (FlashlightHandCosts.Mask(__instance, pileType) || __instance.Visibility != ModelVisibility.Visible ||
                __instance.Model is not { IsMutable: true } card || !card.EnergyCost.CostsX ||
                card.Owner?.Character is not Pippi || !PippiBalance.TryGetNextPlayCost(card, out _))
                return;

            // The original method has already updated the affordability color and the
            // cannot-play indicator using the corrected GetWithModifiers quote.
            ____energyLabel.SetTextAutoSize(card.EnergyCost.GetWithModifiers(CostModifiers.All).ToString());
        }
    }
}

/// <summary>
/// Autoplay spends no energy. Replace only its first native energy-X capture with zero;
/// leave skipXCapture, star capture, and later explicit X-value modifiers untouched.
/// An AsyncLocal frame keeps nested/autoplaying players from sharing a capture flag.
/// </summary>
internal static class PippiAutoEnergyXCost
{
    private sealed class CaptureFrame(CardModel card)
    {
        internal readonly CardModel Card = card;
        internal bool Pending = true;
    }

    private static readonly AsyncLocal<CaptureFrame?> Current = new();

    [HarmonyPatch(typeof(CardCmd), nameof(CardCmd.AutoPlay))]
    private static class EnterAutomaticCapture
    {
        [HarmonyPriority(Priority.First)]
        private static void Prefix(CardModel card, bool skipXCapture, out CaptureFrame? __state)
        {
            __state = Current.Value;
            Current.Value = !skipXCapture && card.EnergyCost.CostsX && card.Owner.Character is Pippi
                ? new CaptureFrame(card) : null;
        }

        // The native async body captures this frame. Restore its caller immediately,
        // not after completion, so unrelated multiplayer actions cannot inherit it.
        private static void Postfix(CaptureFrame? __state) => Current.Value = __state;
        private static Exception? Finalizer(Exception? __exception, CaptureFrame? __state)
        {
            Current.Value = __state;
            return __exception;
        }
    }

    [HarmonyPatch(typeof(CardEnergyCost), nameof(CardEnergyCost.CapturedXValue), MethodType.Setter)]
    private static class CaptureOnlyPaidEnergy
    {
        private static void Prefix(CardModel ____card, ref int value)
        {
            if (Current.Value is not { Pending: true } frame || frame.Card != ____card)
                return;
            frame.Pending = false;
            value = 0;
        }
    }
}
