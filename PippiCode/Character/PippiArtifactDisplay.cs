using System.Runtime.CompilerServices;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.TestSupport;

namespace Pippi.PippiCode.Character;

internal static class PippiArtifactDisplay
{
    private static readonly AsyncLocal<Creature?> Acquiring = new();
    private static readonly ConditionalWeakTable<Creature, Seal> Seals = new();

    private sealed class Seal
    {
        internal int Charges;
        internal int PendingAbsorptions;
    }

    private static Node2D? Body(Creature owner) =>
        !TestMode.IsOn && owner.Player?.Character is Pippi &&
        owner.GetCreatureNode()?.Body is Node2D rig && rig.HasMethod("show_artifact_seal") ? rig : null;

    internal static bool ReplacesBuffVfx(PowerModel power) =>
        power is ArtifactPower && Acquiring.Value == power.Owner && Body(power.Owner) is not null;

    internal static async Task Gain(PlayerChoiceContext context, Creature owner, CardModel card, int charges = 1)
    {
        int before = owner.GetPowerAmount<ArtifactPower>();
        var previous = Acquiring.Value;
        Acquiring.Value = owner;
        try
        {
            await PowerCmd.Apply<ArtifactPower>(context, owner, charges, owner, card);
        }
        finally
        {
            Acquiring.Value = previous;
        }
        int added = owner.GetPowerAmount<ArtifactPower>() - before;
        if (added <= 0 || Body(owner) is not { } body)
            return;
        var seal = Seals.GetOrCreateValue(owner);
        seal.Charges += added;
        body.Call("show_artifact_seal", seal.Charges, true, false);
    }

    [HarmonyPatch(typeof(ArtifactPower), nameof(ArtifactPower.AfterModifyingPowerAmountReceived))]
    private static class Absorb
    {
        private static void Prefix(ArtifactPower __instance, out Seal? __state)
        {
            if (Seals.TryGetValue(__instance.Owner, out __state))
                __state.PendingAbsorptions++;
        }

        private static void Postfix(Seal? __state, ref Task __result)
        {
            if (__state is not null)
                __result = Finish(__result, __state);
        }

        private static async Task Finish(Task decrement, Seal seal)
        {
            try { await decrement; }
            finally { seal.PendingAbsorptions--; }
        }
    }

    [HarmonyPatch(typeof(Hook), nameof(Hook.AfterPowerAmountChanged))]
    private static class Spend
    {
        private static void Prefix(PowerModel power, decimal amount)
        {
            if (power is not ArtifactPower || amount >= 0 || !Seals.TryGetValue(power.Owner, out var seal))
                return;
            seal.Charges = Math.Max(0, seal.Charges + (int)amount);
            Body(power.Owner)?.Call("show_artifact_seal", seal.Charges, false, seal.PendingAbsorptions > 0);
            if (seal.Charges == 0)
                Seals.Remove(power.Owner);
        }
    }

    [HarmonyPatch(typeof(NCreature), "OnPowerRemoved")]
    private static class Clear
    {
        private static void Postfix(NCreature __instance, PowerModel power)
        {
            if (power is ArtifactPower && Seals.Remove(__instance.Entity))
                Body(__instance.Entity)?.Call("show_artifact_seal", 0, false, false);
        }
    }
}
