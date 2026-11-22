using HarmonyLib;
using MegaCrit.Sts2.addons.mega_text;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.UI;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Cards;
using Pippi.PippiCode.Powers;

namespace Pippi.PippiCode.Character;

internal static class PippiEnergyXCost
{
    private static bool TryGetRoll(CardModel card, out int roll)
    {
        roll = 0;
        return card.IsMutable && card.CombatState is not null &&
            PippiFight.For(card.Owner.Creature)?.ReworkXCosts.TryGetValue(card, out roll) == true;
    }

    private static int GetAmountToSpend(CardModel card, int cost)
    {
        var creature = card.Owner.Creature;
        var fight = PippiFight.For(creature);
        if (fight?.FreeXThisTurn.Contains(card) == true)
            return 0;
        decimal bpmCost = creature.GetPower<BpmPower>()?.ApplyEnergyBenefit(cost) ?? cost;
        return (int)(fight?.ApplyEnergyBenefit(bpmCost) ?? bpmCost);
    }

    [HarmonyPatch(typeof(CardEnergyCost), nameof(CardEnergyCost.GetAmountToSpend))]
    private static class Payment
    {
        private static void Postfix(CardEnergyCost __instance, CardModel ____card, ref int __result)
        {
            if (__instance.CostsX)
                __result = TryGetRoll(____card, out _) ? __instance.GetWithModifiers(CostModifiers.All)
                    : GetAmountToSpend(____card, __result);
        }
    }

    [HarmonyPatch(typeof(CardEnergyCost), nameof(CardEnergyCost.GetWithModifiers))]
    private static class RolledPrice
    {
        private static void Postfix(CardEnergyCost __instance, CardModel ____card, CostModifiers modifiers, ref int __result)
        {
            if (!__instance.CostsX || !modifiers.HasFlag(CostModifiers.Local) || !TryGetRoll(____card, out int roll))
                return;
            __result = modifiers.HasFlag(CostModifiers.Global)
                ? (PippiFight.For(____card.Owner.Creature)?.FreeXThisTurn.Contains(____card) == true ? 0 :
                    Math.Max(0, (int)Hook.ModifyEnergyCostInCombat(____card.CombatState!, ____card, roll)))
                : roll;
        }
    }

    [HarmonyPatch(typeof(NCard), "UpdateEnergyCostVisuals")]
    private static class RolledLabel
    {
        private static void Postfix(NCard __instance, MegaLabel ____energyLabel)
        {
            var card = __instance.Model;
            if (__instance.Visibility == ModelVisibility.Visible && card is not null && card.EnergyCost.CostsX && TryGetRoll(card, out _))
                ____energyLabel.SetTextAutoSize(card.EnergyCost.GetWithModifiers(CostModifiers.All).ToString());
        }
    }

    [HarmonyPatch(typeof(CardEnergyCost), nameof(CardEnergyCost.CapturedXValue), MethodType.Setter)]
    private static class Effect
    {
        private static void Prefix(CardEnergyCost __instance, CardModel ____card, ref int value)
        {
            if (__instance.CostsX && TryGetRoll(____card, out int roll))
            {
                value = roll;
                return;
            }
            if (!__instance.CostsX || !____card.IsMutable ||
                ____card.Owner.PlayerCombatState is not { } combat || value >= combat.Energy)
                return;

            // An energy discount preserves the value of the X effect.
            if (GetAmountToSpend(____card, combat.Energy) == value)
                value = combat.Energy;
        }
    }
}
