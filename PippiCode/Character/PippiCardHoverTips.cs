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
        if (__instance is PippiCard { Light: true })
        {
            if (__instance is WaitForApproach)
                added.Add(Detail("APPROACH", "description"));
            if (__instance is BlueZenith zenith)
                added.Add(Detail("ZENITH", zenith.AlreadyClaimed ? "claimed" : "description"));
            if (__instance is ScoreV2Mod { IsMutable: true } && __instance.CombatState != null &&
                PippiFight.For(__instance.Owner.Creature) is { } fight)
            {
                var text = new LocString("gameplay_ui", "PIPPI_LIGHT_SCORE.description");
                text.Add("Points", fight.ScoreV2Bonus(__instance.IsUpgraded ? 2 : 1));
                added.Add(new HoverTip(new LocString("gameplay_ui", "PIPPI_LIGHT_SCORE.title"), text, null));
            }
        }
        if (__instance is PippiCard { Light: false } && __instance.DynamicVars.Values.Any(value => value is PeakDamageVar or PeakValueVar or GrowthBlockVar))
            added.Add(new HoverTip(new LocString("gameplay_ui", "PIPPI_GROWTH.title"),
                new LocString("gameplay_ui", "PIPPI_GROWTH.description"), null));
        if (PippiProtectedExhaust.IsProtected(__instance))
            added.Add(new HoverTip(new LocString("gameplay_ui", "PIPPI_CRITICAL_EXHAUST.title"),
                new LocString("gameplay_ui", "PIPPI_CRITICAL_EXHAUST.description"), null));
        if (added.Count > 0)
            __result = __result.Concat(added);
    }

    private static HoverTip Detail(string name, string field) =>
        new(new LocString("gameplay_ui", $"PIPPI_LIGHT_{name}.title"),
            new LocString("gameplay_ui", $"PIPPI_LIGHT_{name}.{field}"), null);
}
