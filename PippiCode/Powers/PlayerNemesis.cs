using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;

namespace Pippi.PippiCode.Powers;

// Keep the monster's alternating end-of-turn behavior intact.
[HarmonyPatch]
internal static class PlayerNemesis
{
    private static readonly Action<PowerModel> Flash = AccessTools.Method(typeof(PowerModel), "Flash").CreateDelegate<Action<PowerModel>>();
    private sealed class Cycle { internal bool Next; }
    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<NemesisPower, Cycle> Cycles = new();

    [HarmonyPrefix, HarmonyPatch(typeof(NemesisPower), nameof(NemesisPower.AfterSideTurnEnd))]
    private static bool End(NemesisPower __instance, ref Task __result)
    {
        if (__instance.Owner.Player == null) return true;
        __result = Task.CompletedTask;
        return false;
    }

    [HarmonyPostfix, HarmonyPatch(typeof(Hook), nameof(Hook.BeforeHandDraw))]
    private static void Begin(Player player, PlayerChoiceContext playerChoiceContext, ref Task __result)
    {
        if (player.Creature.GetPower<NemesisPower>() is { } power)
            __result = Tick(__result, power, playerChoiceContext);
    }

    private static async Task Tick(Task previous, NemesisPower power, PlayerChoiceContext context)
    {
        await previous;
        var owner = power.Owner;
        if (owner == null || owner.IsDead || owner.GetPower<NemesisPower>() != power) return;
        var cycle = Cycles.GetOrCreateValue(power);
        cycle.Next = !cycle.Next;
        if (cycle.Next) return;
        Flash(power);
        await PowerCmd.Apply<IntangiblePower>(context, owner, 1, owner, null);
    }

    [HarmonyPostfix, HarmonyPatch(typeof(PowerModel), nameof(PowerModel.SmartDescription), MethodType.Getter)]
    private static void Smart(PowerModel __instance, ref LocString __result) =>
        Describe(__instance, ref __result);

    [HarmonyPostfix, HarmonyPatch(typeof(PowerModel), nameof(PowerModel.Description), MethodType.Getter)]
    private static void Describe(PowerModel __instance, ref LocString __result)
    {
        if (__instance is NemesisPower { IsMutable: true } n && n.Owner?.Player != null)
            __result = new("powers", "PIPPI-PLAYER_NEMESIS.description");
    }
}
