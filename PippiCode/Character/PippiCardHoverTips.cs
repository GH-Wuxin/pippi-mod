using HarmonyLib;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using Pippi.PippiCode.Cards;

namespace Pippi.PippiCode.Character;

[HarmonyPatch(typeof(CardModel), nameof(CardModel.HoverTips), MethodType.Getter)]
internal static class PippiCardHoverTips
{
    private static void Postfix(CardModel __instance, ref IEnumerable<IHoverTip> __result)
    {
        if (__instance is not PippiCard)
            return;
        var added = new List<IHoverTip>();
        if (__instance is PippiCard { Light: false } && __instance.DynamicVars.Values.Any(value => value is PeakDamageVar or PeakValueVar or GrowthBlockVar))
            added.Add(new HoverTip(new LocString("gameplay_ui", "PIPPI_GROWTH.title"),
                new LocString("gameplay_ui", "PIPPI_GROWTH.description"), null));
        if (PippiProtectedExhaust.IsProtected(__instance))
            added.Add(new HoverTip(new LocString("gameplay_ui", "PIPPI_CRITICAL_EXHAUST.title"),
                new LocString("gameplay_ui", "PIPPI_CRITICAL_EXHAUST.description"), null));
        if (added.Count > 0)
            __result = __result.Concat(added);
    }
}
