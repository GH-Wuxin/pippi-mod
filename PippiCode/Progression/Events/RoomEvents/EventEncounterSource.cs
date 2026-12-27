using System.Runtime.CompilerServices;
using HarmonyLib;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Runs;

namespace Pippi.PippiCode.Progression.Events;

// GenerateMonsters has no run argument. Keep it on the mutable encounter only,
// avoiding global state and canonical model mutations when several rooms load.
[HarmonyPatch(typeof(EncounterModel), nameof(EncounterModel.GenerateMonstersWithSlots))]
internal static class EventEncounterSource
{
    private static readonly ConditionalWeakTable<EncounterModel, IRunState> Runs = new();
    internal static IRunState Run(EncounterModel model) => Runs.GetValue(model,
        _ => throw new InvalidOperationException("Missing event encounter run"));
    private static void Prefix(EncounterModel __instance, IRunState runState)
    {
        if (__instance is SectionEncounter or WagerEncounter)
            Runs.AddOrUpdate(__instance, runState);
    }
}
