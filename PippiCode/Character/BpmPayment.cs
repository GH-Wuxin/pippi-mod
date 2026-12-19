using HarmonyLib;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.Models;
using Pippi.PippiCode.Cards;
using Pippi.PippiCode.Powers;

namespace Pippi.PippiCode.Character;

// Keep card prices intact. Queries may run repeatedly in the hand, during
// targeting, and when validating a remote play. Only SpendResources commits.
internal static class BpmPayment
{
    private static int PrintedPayment(CardModel card) => card switch
    {
        FlashlightMod or Quaver { Light: false } => card.DynamicVars["Bpm"].IntValue,
        Quaver => 20,
        Down { Light: true } => 30,
        BassdropFreaks { Light: true } => 40,
        TempoBrake { Light: false } => 20,
        _ => 0
    };

    private static BpmPower? ReserveFor(CardModel card, PlayerCombatState state)
    {
        if (!card.IsMutable || card.Owner?.PlayerCombatState != state || card.CombatState == null ||
            card.EnergyCost.CostsX || LightMode.For(card.Owner)) return null;
        return card.Owner.Creature.GetPower<BpmPower>();
    }

    internal static int Available(CardModel card, int bpm)
    {
        int floor = card.Owner.Creature.HasPower<FreedomDivePower>() ? FreedomDivePower.Floor : 0;
        return PippiBalanceRules.AvailableEnergy(bpm, floor, PrintedPayment(card));
    }

    internal static int AfterPayment(CardModel card, int bpm)
    {
        if (card.Pile?.Type != PileType.Hand || card.EnergyCost.CostsX ||
            card.Owner.PlayerCombatState is not { } state || LightMode.For(card.Owner)) return bpm;
        int missing = card.EnergyCost.GetWithModifiers(CostModifiers.All) - state.Energy;
        return missing > 0 && missing <= Available(card, bpm) &&
            !Hook.ShouldPayExcessEnergyCostWithStars(card.CombatState!, card.Owner)
                ? bpm - missing * PippiBalanceRules.BpmPerEnergy : bpm;
    }

    [HarmonyPatch(typeof(PlayerCombatState), nameof(PlayerCombatState.HasEnoughResourcesFor))]
    private static class Check
    {
        private static void Postfix(PlayerCombatState __instance, CardModel card, ref UnplayableReason reason, ref bool __result)
        {
            if (__result || reason != UnplayableReason.EnergyCostTooHigh ||
                ReserveFor(card, __instance) is not { } bpm) return;
            int missing = card.EnergyCost.GetWithModifiers(CostModifiers.All) - __instance.Energy;
            if (missing <= 0 || missing > Available(card, bpm.Amount)) return;
            reason = UnplayableReason.None;
            __result = true;
        }
    }

    [HarmonyPatch(typeof(CardModel), nameof(CardModel.SpendResources))]
    private static class Pay
    {
        // Use the game's payment methods to retain native history, star costs
        // and energy-spent triggers. Autoplays and replays never come through here.
        private static readonly Func<CardModel, int, Task> Energy =
            AccessTools.MethodDelegate<Func<CardModel, int, Task>>(AccessTools.Method(typeof(CardModel), "SpendEnergy"));
        private static readonly Func<CardModel, int, Task> Stars =
            AccessTools.MethodDelegate<Func<CardModel, int, Task>>(AccessTools.Method(typeof(CardModel), "SpendStars"));

        private static bool Prefix(CardModel __instance, ref Task<(int, int)> __result)
        {
            var card = __instance;
            if (!card.IsMutable || card.Owner?.PlayerCombatState is not { } state || ReserveFor(card, state) is not { } bpm ||
                bpm.Amount < PippiBalanceRules.Reserve + PippiBalanceRules.BpmPerEnergy) return true;
            int energy = state.Energy;
            int missing = card.EnergyCost.GetAmountToSpend() - energy;
            if (missing <= 0 || missing > Available(card, bpm.Amount) ||
                Hook.ShouldPayExcessEnergyCostWithStars(card.CombatState!, card.Owner)) return true;
            int stars = Math.Max(0, card.GetStarCostWithModifiers());
            __result = Split(card, bpm, energy, stars, missing * PippiBalanceRules.BpmPerEnergy);
            return false;
        }

        private static async Task<(int, int)> Split(CardModel card, BpmPower bpm, int energy, int stars, int amount)
        {
            await PowerCmd.ModifyAmount(new ThrowingPlayerChoiceContext(), bpm, -amount, card.Owner.Creature, card);
            await Energy(card, energy);
            await Stars(card, stars);
            return (energy, stars);
        }
    }
}
