using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Events;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Enchantments;
using MegaCrit.Sts2.Core.Models.Events;
using Pippi.PippiCode.Cards;

namespace Pippi.PippiCode;

/// <summary>
/// These exhausts are resource limits, including after upgrade or an old save's enchantment.
/// Other exhausting cards remain legitimate Souls Power targets.
/// </summary>
public static class PippiProtectedExhaust
{
    private static readonly HashSet<string> ProtectedTypes =
    [
        "SaveMe", "Replay", "SongSelect", "Warmup", "EzPower", "SkipIntro",
        "Doubletap", "CycleHit", "AutoMod", "FuriosoMelodia",
        "RelaxMod", "NoFailMod", "FlashlightMod", "TheUnforgiving", "DiscoPrince",
        // Exhausting cards with repeatable permanent/run-economic benefits.
        "FarmPp", "CampOvertime", "MapBounty", "ScoreV2Mod"
    ];

    public static bool IsProtected(CardModel card) =>
        card is PippiCard && !card.IsDupe
        && card is not NoFailMod { Light: true, GeneratedByModForm: false }
        && ProtectedTypes.Contains(card.GetType().Name);

    [HarmonyPatch(typeof(CardModel), nameof(CardModel.RemoveKeyword))]
    private static class KeepCriticalKeyword
    {
        private static bool Prefix(CardModel __instance, CardKeyword keyword) =>
            keyword != CardKeyword.Exhaust || !IsProtected(__instance);
    }

    [HarmonyPatch(typeof(CardModel), nameof(CardModel.GetKeywordsWithSources))]
    private static class RestoreCriticalKeyword
    {
        private static void Postfix(CardModel __instance, KeywordSources sources,
            ref IReadOnlySet<CardKeyword> __result)
        {
            if (sources.HasFlag(KeywordSources.Local) && IsProtected(__instance) &&
                !__result.Contains(CardKeyword.Exhaust))
                __result = new HashSet<CardKeyword>(__result) { CardKeyword.Exhaust };
        }
    }

    [HarmonyPatch(typeof(SoulsPower), nameof(SoulsPower.CanEnchant))]
    private static class ExcludeInvalidEnchantment
    {
        private static void Postfix(CardModel card, ref bool __result)
        {
            if (IsProtected(card))
                __result = false;
        }
    }

    [HarmonyPatch(typeof(GraveOfTheForgotten), "GenerateInitialOptions")]
    private static class ExplainLockedNativeOption
    {
        private static void Postfix(GraveOfTheForgotten __instance, ref IReadOnlyList<EventOption> __result)
        {
            if (__instance.Owner is not { } owner || !owner.Deck.Cards.Any(IsProtected))
                return;
            __result = __result.Select(option =>
                option.IsLocked && option.TextKey.EndsWith("CONFRONT_LOCKED", StringComparison.Ordinal)
                    ? new EventOption(__instance, null, option.Title,
                        new LocString("events", "PIPPI_PP.PROTECTED_EXHAUST"),
                        option.TextKey, option.HoverTips)
                    : option).ToArray();
        }
    }
}
