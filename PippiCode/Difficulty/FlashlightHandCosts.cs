using HarmonyLib;
using MegaCrit.Sts2.addons.mega_text;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.UI;
using MegaCrit.Sts2.Core.Nodes.Cards;
using Godot;

namespace Pippi.PippiCode.Difficulty;

internal static class FlashlightHandCosts
{
    internal static bool Mask(NCard view, PileType pileType) =>
        pileType == PileType.Hand && view.Visibility == ModelVisibility.Visible &&
        view.Model is { IsMutable: true, CombatState: { } combat } &&
        PippiChallengeModes.Flashlight(combat.RunState);

    [HarmonyPatch(typeof(NCard), "UpdateEnergyCostVisuals")]
    private static class Energy
    {
        private static void Postfix(NCard __instance, PileType pileType,
            MegaLabel ____energyLabel, TextureRect ____energyIcon)
        {
            // Keep the original icon, theme colors and unplayable overlays.
            if (____energyIcon.Visible && Mask(__instance, pileType))
                ____energyLabel.SetTextAutoSize("?");
        }
    }

    [HarmonyPatch(typeof(NCard), "UpdateStarCostVisuals")]
    private static class Stars
    {
        private static void Postfix(NCard __instance, PileType pileType,
            MegaLabel ____starLabel, TextureRect ____starIcon)
        {
            if (____starIcon.Visible && Mask(__instance, pileType))
                ____starLabel.SetTextAutoSize("?");
        }
    }

    // This purely visual reroll tween writes numerical text outside the normal refresh routine.
    [HarmonyPatch(typeof(NCard), nameof(NCard.PlayRandomizeCostAnim))]
    private static class CostRerollAnimation
    {
        private static bool Prefix(NCard __instance) => !Mask(__instance, __instance.DisplayingPile);
    }
}
