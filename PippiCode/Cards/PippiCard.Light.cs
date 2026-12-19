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
    protected sealed override IEnumerable<DynamicVar> CanonicalVars => LightValues is { } light
        ? ChartRules.PreviewVars(this, light.Create(StandardVars))
        : StandardVars;

    protected override void AddExtraArgsToDescription(LocString description) =>
        ChartRules.AddPreviewArgs(this, description);
    protected virtual IEnumerable<CardKeyword> StandardKeywords => base.CanonicalKeywords;
    protected override bool ShouldGlowGoldInternal =>
        IsMutable && Owner?.PlayerCombatState != null && Light && Pile?.Type == PileType.Hand
            ? ChartRules.For(Owner).Highlights(this)
            : base.ShouldGlowGoldInternal;

    public override bool GainsBlock => this is (Replay or SkipIntro) && Light;

    public override CardRarity Rarity => !Light ? base.Rarity : this switch
    {
        SidetrackedDay or CycleHit or SaveMe => CardRarity.Common,
        WaitForApproach or KiaiTime => CardRarity.Uncommon,
        MyLove or SpeedChange or PenDefense or BreakSection => CardRarity.Uncommon,
        CrossScreen or FullScreenJump or TouchDeviceMod or SpunOutMod => CardRarity.Uncommon,
        BoxSelect or EzPower or KeySequence or RestSlider => CardRarity.Rare,
        _ => base.Rarity
    };

    public override TargetType TargetType => this is (SliderTick or FingerSwitch) && Light
        ? TargetType.AnyEnemy : base.TargetType;

    public sealed override IEnumerable<CardKeyword> CanonicalKeywords => !Light ? StandardKeywords : this switch
    {
        NewBeginnings => [BeatmapCard.Beatmap, CardKeyword.Exhaust, CardKeyword.Innate],
        Circles or Quaver or SidetrackedDay or CycleHit => [BeatmapCard.Beatmap],
        TearRain or TowerOfHeaven or AFoolMoonNight or CantDefeatAirman => [BeatmapCard.Beatmap],
        Lionheart or FirstStorm or KyouranHeyKids or MouIiKai => [BeatmapCard.Beatmap],
        MyLove or EverythingWillFreeze or Uta or AscensionToHeaven => [BeatmapCard.Beatmap],
        BassdropFreaks or Gumbarlzo or Mmmmmmm or ImageMaterial => [BeatmapCard.Beatmap],
        AiNoSukima or SoundChimera or Ooparts or ThroughTheFireAndFlames => [BeatmapCard.Beatmap],
        OperationZenithfall or YuuakuNoInori or FreedomDive => [BeatmapCard.Beatmap],
        KyuKurarin or Padoru or Down or NoTitle => [BeatmapCard.Beatmap, CardKeyword.Exhaust],
        HeatAbnormal => [BeatmapCard.Beatmap, Delete],
        TrueDjMag or GenryuuKaiko or RuleCut => [BeatmapCard.Beatmap, CardKeyword.Exhaust],
        DaidaiGenome or Tsukinami or CapriccioInBlue or YomiYori => [BeatmapCard.Beatmap, CardKeyword.Exhaust],
        SaveMe or AngeDuBlancPur => [BeatmapCard.Beatmap, CardKeyword.Retain],
        Warmup or Miss or PenLift or NewCombo => [CardKeyword.Exhaust],
        BonusPp or DeleteBeatmap or Opener or EndingSpike => [CardKeyword.Exhaust],
        KiaiTime or AddToCollection or SongSelect or CampOvertime => [CardKeyword.Exhaust],
        HitThreeHundred or PracticeLoop or MapBounty or DoubleTimeMod => [CardKeyword.Exhaust],
        RelaxMod or CinemaMod or CommunityRhythmGame or AutoMod => [CardKeyword.Exhaust],
        FlashlightMod => [CardKeyword.Exhaust],
        CountIn or Replay or Stack or Flow => [],
        LowAr or GripTape or TempoBrake or HitWindow => [],
        GuideRing or Jump or RepeatSlider or global::Pippi.PippiCode.Cards.Stream => [],
        FarmPp or SnapStop or Accelerando or OffBeat => [],
        FollowPoints or DoubleNote or SliderTick or HighAr => [],
        SpeedChange or PenDefense or BreakSection or Bookmark => [],
        SalvageCombo => [CardKeyword.Exhaust],
        Doubletap or SkipIntro or SightRead => [],
        OffsetShift or ScorePush or MapEditor or FingerSwitch => [],
        PenPry or SideToSide or AimLock or Fingerlock => [],
        CrossScreen or Reupload or FullScreenJump or ComboX2 => [],
        Overaim or TouchDeviceMod or ChordSnap or BurningHeart => [],
        Burst or BpFifty or SlashAlt or Supporter => [],
        ComboBreak or SpunOutMod or HitSound or MuscleMemory => [],
        BackhandFlick or Spectate or Mutual or BoxSelect => [],
        KeySequence or AutopilotMod or PpRework or Composure => [],
        NumberOne or RestSlider or HalfTimeMod => [],
        PerfectMod or SeeYouNextTime => [BaseLib.Cards.BaseLibKeywords.Purge],
        SuddenDeathMod or ModForm => [],
        WaitForApproach or SliderTail => [CardKeyword.Retain],
        DiscoPrince => [BeatmapCard.Beatmap, CardKeyword.Exhaust, CardKeyword.Retain],
        TheUnforgiving => [BeatmapCard.Beatmap, CardKeyword.Retain, Delete],
        FuriosoMelodia => [BeatmapCard.Beatmap, Delete],
        BlueZenith => StandardKeywords,
        EzPower => [Delete],
        NoFailMod => [CardKeyword.Retain, Delete],
        _ => StandardKeywords
    };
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
            if (__instance is StrikePippi { RiceActive: true } strike)
                __result = new LocString("cards", strike.Id.Entry + ".riceDescription");
            else if (__instance is PippiCard { Light: true } card && LightCardValues.All.ContainsKey(card.GetType()))
                __result = new LocString("cards", card.Id.Entry + ".lightDescription");
        }
    }
}
