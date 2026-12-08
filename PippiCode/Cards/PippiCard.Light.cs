using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using Pippi.PippiCode.Character;

namespace Pippi.PippiCode.Cards;

public abstract partial class PippiCard
{
    // Native clones inherit this stamp. Replays and upgraded preview copies keep their own rules.
    private bool? _lightTemplate;
    internal bool Light => IsCanonical ? LightMode.Current : _lightTemplate ?? LightMode.Current;
    private LightCardValues? LightValues => Light ? LightCardValues.All.GetValueOrDefault(GetType()) : null;
    protected override int CanonicalEnergyCost => LightValues?.Cost ?? base.CanonicalEnergyCost;
    protected virtual IEnumerable<DynamicVar> StandardVars => base.CanonicalVars;
    protected sealed override IEnumerable<DynamicVar> CanonicalVars => LightValues?.Create(StandardVars) ?? StandardVars;
    protected virtual IEnumerable<CardKeyword> StandardKeywords => base.CanonicalKeywords;
    public sealed override IEnumerable<CardKeyword> CanonicalKeywords =>
        Light && this is (Opener or HitThreeHundred or Ooparts or Miss) ? [.. StandardKeywords, CardKeyword.Exhaust] : StandardKeywords;
    protected virtual void UpgradeStandard() => base.OnUpgrade();
    protected sealed override void OnUpgrade()
    {
        if (LightValues is { } values) values.Upgrade(this);
        else UpgradeStandard();
    }

    // The native catalogue caches these three fields on a singleton. Refresh only the template
    // when entering a run (or opening the catalogue) under a different ruleset.
    private static readonly AccessTools.FieldRef<CardModel, DynamicVarSet?> TemplateVars = AccessTools.FieldRefAccess<CardModel, DynamicVarSet?>("_dynamicVars");
    private static readonly AccessTools.FieldRef<CardModel, CardEnergyCost?> TemplateCost = AccessTools.FieldRefAccess<CardModel, CardEnergyCost?>("_energyCost");
    private static readonly AccessTools.FieldRef<CardModel, HashSet<CardKeyword>?> TemplateKeywords = AccessTools.FieldRefAccess<CardModel, HashSet<CardKeyword>?>("_keywords");

    // A card can also receive Exhaust from best pp or another effect. The game
    // records that source even if the card already has its own Exhaust keyword.
    private static readonly AccessTools.FieldRef<CardModel, HashSet<CardKeyword>> ExternalKeywords =
        AccessTools.FieldRefAccess<CardModel, HashSet<CardKeyword>>("_keywordsAddedFromOutside");

    protected void RemovePrintedKeyword(CardKeyword keyword)
    {
        if (!ExternalKeywords(this).Contains(keyword))
            RemoveKeyword(keyword);
    }

    internal void RemovePrintedExhaust() => RemovePrintedKeyword(CardKeyword.Exhaust);
    [HarmonyPatch]
    private static class SelectTemplate
    {
        private static IEnumerable<System.Reflection.MethodBase> TargetMethods()
        {
            yield return AccessTools.Method(typeof(CardModel), nameof(ToMutable));
            yield return AccessTools.PropertyGetter(typeof(CardModel), nameof(DynamicVars));
            yield return AccessTools.PropertyGetter(typeof(CardModel), nameof(EnergyCost));
            yield return AccessTools.PropertyGetter(typeof(CardModel), "LocalKeywords");
        }
        private static void Prefix(CardModel __instance)
        {
            if (__instance is not PippiCard { IsCanonical: true } card) return;
            bool light = LightMode.Current;
            if (card._lightTemplate == light) return;
            card._lightTemplate = light;
            TemplateVars(card) = null;
            TemplateCost(card) = null;
            TemplateKeywords(card) = null;
        }
    }

    [HarmonyPatch(typeof(CardModel), nameof(Description), MethodType.Getter)]
    private static class LocalizedText
    {
        private static void Postfix(CardModel __instance, ref LocString __result)
        {
            if (__instance is PippiCard { Light: true } card && LightCardValues.All.ContainsKey(card.GetType()))
                __result = new LocString("cards", card.Id.Entry + ".lightDescription");
        }
    }
}
