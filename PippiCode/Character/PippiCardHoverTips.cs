using HarmonyLib;
using Pippi.PippiCode.Act4;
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
        if (__instance.IsMutable && __instance.Pile?.Type == MegaCrit.Sts2.Core.Entities.Cards.PileType.Hand &&
            __instance.CombatState?.Enemies is { } enemies)
            foreach (var c in enemies)
                if (c.Monster is Ppy && c.GetPower<PpyTimingPower>() is { } timing && timing.Marks(__instance))
                    __result = timing.HoverTips.Concat(__result);
        if (__instance is not PippiCard)
            return;
        var added = new List<IHoverTip>();
        if (__instance is PippiCard { Light: true })
        {
            if (__instance is BlueZenith zenith)
                added.Add(Detail("ZENITH", zenith.AlreadyClaimed ? "claimed" : "description"));
        }
        if (__instance is PippiCard { Light: false } && __instance.DynamicVars.Values.Any(value => value is PeakDamageVar or PeakValueVar))
            added.Add(new HoverTip(new LocString("gameplay_ui", "PIPPI_GROWTH.title"),
                new LocString("gameplay_ui", "PIPPI_GROWTH.description"), null));
        if (added.Count > 0)
            __result = __result.Concat(added);
    }

    private static HoverTip Detail(string name, string field) =>
        new(new LocString("gameplay_ui", $"PIPPI_LIGHT_{name}.title"),
            new LocString("gameplay_ui", $"PIPPI_LIGHT_{name}.{field}"), null);
}
