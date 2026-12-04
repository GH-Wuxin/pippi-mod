using HarmonyLib;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Models.Monsters;
using MegaCrit.Sts2.Core.Models.Encounters;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Models.Powers;

namespace Pippi.PippiCode.Difficulty;

internal static partial class WhitecarRules
{
    internal static int Inhale => Active ? 14 : 7;
    internal static int Reload => Active ? 6 : 3;
    internal static int Repeater => Active ? 4 : 2;
    internal static int MerchantHits => Active ? 10 : 8;
    internal static int MerchantFrail => Active ? 2 : 1;
    private static bool InRoom<T>() => RunManager.Instance.DebugOnlyGetState()?.CurrentRoom is CombatRoom { Encounter: T };
    private static int PlusQuarter(int n) => (n * 5 + 3) / 4;

    private static void Monsters(Harmony harmony)
    {
        // Overgrowth
        Apply<FuzzyWurmCrawler, StrengthPower>("Inhale", _ => Inhale);
        Stat<Nibbit>("HissStrengthGain", n => n + 3);
        ShareBlock<Nibbit>("SliceMove");
        Slime<LeafSlimeM>(3);
        Slime<TwigSlimeM>(2);
        Apply<CubexConstruct, ArtifactPower>(Entry, n => n + 2);
        Apply<CubexConstruct, StrengthPower>("ChargeUpMove", _ => 4);
        Apply<CubexConstruct, StrengthPower>("RepeaterBlastMove", _ => Repeater);
        Apply<Flyconid, VulnerablePower>("VulnerableSporesMove", _ => 3);
        Apply<Flyconid, FrailPower>("FrailSporesMove", _ => 3);
        SplitPile<EyeWithTeeth>("DistractMove", nameof(OneDazed));
        Apply<Inklet, SlipperyPower>(Entry, _ => 2);
        Hits<Inklet>("WhirlwindMove", 4);
        Apply<Mawler, VulnerablePower>("RoarMove", _ => 4);
        Hits<Mawler>("ClawMove", 3);
        ShareStrength<BruteRubyRaider>("RoarMove");
        Apply<TrackerRubyRaider, FrailPower>("TrackMove", _ => 3);
        Block<CrossbowRubyRaider>("ReloadMove", _ => Reload);
        Apply<SlitheringStrangler, ConstrictPower>("ConstrictMove", _ => 5);
        Apply<SnappingJaxfruit, StrengthPower>("EnergyOrb", _ => 4);
        Hits<VineShambler>("SwipeMove", 3);
        Apply<BygoneEffigy, StrengthPower>("WakeMove", _ => 20);
        Apply<Byrdonis, TerritorialPower>(Entry, _ => 2);
        Stat<Byrdonis>("PeckRepeat", n => n + 1);
        Hits<PhrogParasite>("LashMove", 5);
        SplitPile<PhrogParasite>("InfectMove", nameof(Infection));
        Apply<Wriggler, StrengthPower>("WriggleMove", _ => 4);
        Stat<CeremonialBeast>("PlowStrength", n => n + 2);
        After<CeremonialBeast>(harmony, "PlowMove", PlowRitual);
        ShareStrength<KinPriest>("RitualMove");
        Hits<KinPriest>("BeamMove", 4);
        After<Vantom>(harmony, "PrepareMove", m => Grant<SlipperyPower>(m, 2));
        Hits<Vantom>("InkyLanceMove", 3);

        // Underdocks
        Stat<CorpseSlug>("RavenousStr", n => n + 3);
        Stat<CorpseSlug>("WhipSlapRepeat", n => InRoom<CorpseSlugsWeak>() ? n : 3);
        Stat<Seapunk>("BubbleStr", n => n + 2);
        Stat<Seapunk>("SpinningKickRepeat", n => n + 1);
        Apply<SludgeSpinner, StrengthPower>("RageMove", _ => 6);
        Stat<Toadpole>("SpikenAmount", _ => 4);
        Stat<Toadpole>("SpikeSpitRepeat", n => n + 1);
        Stat<CalcifiedCultist>("IncantationAmount", n => n + 2);
        Stat<DampCultist>("IncantationAmount", n => n + 2);
        Apply<FossilStalker, SuckPower>(Entry, _ => 5);
        AppliedInstance<GremlinMerc>(Entry, _ => 30);
        Stat<GremlinMerc>("DoubleSmashRepeat", _ => 3);
        SplitPile<HauntedShip>("HauntMove", nameof(TwoDazed));
        Stat<HauntedShip>("StompRepeat", n => n + 1);
        Stat<GasBomb>("ExplodeDamage", n => n + 6);
        Apply<PunchConstruct, ArtifactPower>(Entry, n => n + 2);
        Stat<PunchConstruct>("FastPunchRepeat", _ => 3);
        Apply<PunchConstruct, FrailPower>("FastPunchMove", _ => 2);
        Apply<SewerClam, StrengthPower>("PressurizeMove", _ => 8);
        Apply<TwoTailedRat, FrailPower>("ScreechMove", _ => 2);
        DoubleSingle<TwoTailedRat>("ScratchMove", "ScratchDamage");
        Stat<PhantasmalGardener>("EnlargeStr", n => 2 * n);
        Stat<PhantasmalGardener>("FlailRepeat", _ => 4);
        Stat<SkulkingColony>("InertiaStrengthGain", n => n + 3);
        Stat<SkulkingColony>("PiercingStabsRepeat", _ => 3);
        Apply<TerrorEel, VigorPower>("ThrashMove", _ => 12);
        Stat<LagavulinMatriarch>("DebuffAmount", _ => -4);
        Stat<LagavulinMatriarch>("DisembowelRepeat", _ => 3);
        Stat<SoulFysh>("ScreamMoveAmount", _ => 5);
        Bind<SoulFysh>("GazeMove", m => m.Name == nameof(CardPileCmd.AddGeneratedCardToCombat), replacement: nameof(Gaze));
        Apply<WaterfallGiant, SteamEruptionPower>("PressurizeMove", n => n + 10);
        Apply<WaterfallGiant, SteamEruptionPower>("PressureGunMove", n => n + 10);

        // Hive
        After<BowlbugRock>(harmony, Entry, m => Grant<StrengthPower>(m, 9));
        ShareBlock<BowlbugEgg>("BiteMove");
        Stat<BowlbugNectar>("BuffStrengthGain", n => n + 6);
        Hits<BowlbugSilk>("ThrashMove", 3);
        Apply<Exoskeleton, StrengthPower>("EnrageMove", _ => 5);
        Stat<Exoskeleton>("SkitterRepeats", n => InRoom<ExoskeletonsWeak>() ? n : n + 1);
        Stat<Tunneler>("BlockGain", PlusQuarter);
        Stat<Tunneler>("FromBelowDamage", PlusQuarter);
        Hits<Chomper>("ClampMove", 3);
        SplitPile<Chomper>("ScreechMove", nameof(OneDazed));
        Stat<LouseProgenitor>("GrowStrength", n => 2 * n);
        Apply<LouseProgenitor, CurlUpPower>(Entry, PlusQuarter);
        Status<Myte>(3);
        Bind<Myte>("ToxicMove", m => m.Name == nameof(CardPileCmd.AddToCombatAndPreview), "count", n => n + 1);
        Stat<Myte>("SuckStrength", n => n + 2);
        Stat<Ovicopter>("NutritionalPasteStrengthAmount", n => 2 * n);
        DoubleSingle<ToughEgg>("NibbleMove", "NibbleDamage");
        Apply<SlumberingBeetle, StrengthPower>("RolloutMove", _ => 5);
        Apply<SpinyToad, ThornsPower>("SpikesMove", _ => 8);
        Apply<SpinyToad, ThornsPower>("ExplosionMove", _ => -8);
        Stat<SpinyToad>("ExplosionDamage", PlusQuarter);
        After<TheObscura>(harmony, "IllusionMove", SecondIllusion);
        Apply<TheObscura, StrengthPower>("WailMove", _ => 6);
        ShareStrength<DecimillipedeSegment>("BulkMove");
        Hits<DecimillipedeSegment>("WritheMove", 3);
        Apply<Entomancer, PersonalHivePower>(Entry, _ => 2);
        Stat<Entomancer>("BeesRepeat", n => n + 1);
        Apply<InfestedPrism, VitalSparkPower>(Entry, n => n + 1);
        Stat<InfestedPrism>("WhirlwindRepeat", _ => 4);
        Stat<Crusher>("BugStingTimes", n => n + 1);
        Stat<KnowledgeDemon>("PonderStrength", n => n + 4);
        Hits<KnowledgeDemon>("KnowledgeOverwhelmingMove", 4);
        Stat<TheInsatiable>("SandpitAmount", n => Math.Max(1, n - 1));
        Stat<TheInsatiable>("SalivateStrength", n => 2 * n);

        // Glory, summoned bots and event encounters. The Mysterious Knight
        // inherits the Flail Knight's own move implementations.
        Apply<DevotedSculptor, RitualPower>("ForbiddenIncantationMove", _ => 15);
        Apply<ScrollOfBiting, StrengthPower>("MoreTeethMove", _ => 4);
        Hits<ScrollOfBiting>("ChewState", n => InRoom<ScrollsOfBitingWeak>() ? n : 3);
        Apply<LivingShield, RampartPower>(Entry, _ => 35);
        Hits<TurretOperator>("UnloadMove", 6, previews: 2);
        Stat<Axebot>("BootUpStrGain", n => 2 * n);
        Block<Guardbot>("GuardMove", _ => 25);
        Status<Noisebot>(3);
        After<Noisebot>(harmony, "NoiseMove", Noise);
        Apply<Stabbot, FrailPower>("StabMove", _ => 2);
        Apply<Zapbot, HighVoltagePower>(Entry, _ => 4);
        Apply<FrogKnight, StrengthPower>("ForTheQueenMove", _ => 10);
        Stat<GlobeHead>("GalvanicPowerAmount", n => n + 4);
        Hits<GlobeHead>("ThunderStrike", 4);
        Hits<OwlMagistrate>("PeckAssaultMove", 7);
        Apply<OwlMagistrate, VulnerablePower>("VerdictMove", _ => 6);
        Apply<SlimedBerserker, StrengthPower>("LeechingHugMove", _ => 6);
        Hits<SlimedBerserker>("FuriousPummelingMove", 5);
        Stat<TheLost>("DebilitatingSmogStrengthStealAmount", _ => 3);
        Stat<TheForgotten>("DebilitatingSmogDexStealAmount", _ => 3);
        Apply<FlailKnight, StrengthPower>("WarChantMove", _ => 6);
        Hits<FlailKnight>("FlailMove", 3);
        Hits<SpectralKnight>("SoulFlameMove", 4);
        Stat<MagiKnight>("BombDamage", PlusQuarter);
        Apply<MechaKnight, ArtifactPower>(Entry, _ => 4);
        Apply<MechaKnight, StrengthPower>("WindupMove", _ => 8);
        Apply<SoulNexus, VulnerablePower>("DrainLifeMove", _ => 3);
        Apply<SoulNexus, WeakPower>("DrainLifeMove", _ => 3);
        Stat<SoulNexus>("MaelstromRepeat", _ => 5);
        AppliedInstance<Aeonglass>(Entry, _ => 4);
        Stat<Aeonglass>("EyeLasersRepeat", n => n + 1);
        Stat<Queen>("ChainsOfBindingAmount", n => n + 1);
        Hits<Queen>("OffWithYourHeadMove", 6);
        Stat<TestSubject>("EnrageAmount", n => n + 1);
        Stat<TestSubject>("BurningGrowlBurnCount", n => n + 1);
        After<TestSubject>(harmony, "RespawnMove", SubjectPhase);
        Bind<TestSubject>("RespawnMove", m => m.DeclaringType == typeof(PowerCmd) && m.Name == nameof(PowerCmd.Remove)
            && m.IsGenericMethod && m.GetGenericArguments()[0] == typeof(PainfulStabsPower), replacement: nameof(KeepStabs));
        Hits<FakeMerchantMonster>("SpewCoinsMove", 10);
        Apply<FakeMerchantMonster, FrailPower>("ThrowRelicMove", _ => MerchantFrail);
    }
}
