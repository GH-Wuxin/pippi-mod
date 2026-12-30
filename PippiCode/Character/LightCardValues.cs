using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using Pippi.PippiCode.Cards;
using MegaCrit.Sts2.Core.ValueProps;

namespace Pippi.PippiCode.Character;

internal sealed class LightCardValues(int cost, int upgradedCost, params (string Name, decimal Base, decimal Upgraded)[] values)
{
    internal int Cost => cost;
    internal static readonly IReadOnlyDictionary<Type, LightCardValues> All = new Dictionary<Type, LightCardValues>
    {
        [typeof(Marathon)] = new(0, 0, ("TurnBlock", 9, 11)),
        [typeof(LongStreamPractice)] = new(0, 0),
        [typeof(ScoreV2Mod)] = new(3, 3),
        [typeof(BlueZenith)] = new(0, 0),
        [typeof(NewBeginnings)] = new(0, 0, ("Cards", 1, 2)),
        [typeof(Circles)] = new(1, 1, ("Damage", 7, 10)),
        [typeof(KyuKurarin)] = new(0, 0, ("Cards", 3, 4)),
        [typeof(Quaver)] = new(0, 0, ("Block", 10, 13)),
        [typeof(Padoru)] = new(1, 0),
        [typeof(TearRain)] = new(0, 0, ("Block", 8, 11), ("ExhaustCount", 1, 2)),
        [typeof(TowerOfHeaven)] = new(1, 1, ("Block", 5, 8)),
        [typeof(AngeDuBlancPur)] = new(4, 4, ("Block", 14, 19)),
        [typeof(Down)] = new(0, 0, ("Damage", 8, 10)),
        [typeof(AFoolMoonNight)] = new(1, 1, ("Damage", 4, 5)),
        [typeof(CantDefeatAirman)] = new(1, 1, ("Damage", 6, 8)),
        [typeof(Lionheart)] = new(1, 1, ("Damage", 9, 12), ("Block", 7, 9)),
        [typeof(FirstStorm)] = new(1, 1, ("Damage", 6, 8)),
        [typeof(KyouranHeyKids)] = new(1, 1, ("Damage", 35, 45)),
        [typeof(NoTitle)] = new(0, 0),
        [typeof(MouIiKai)] = new(0, 0),
        [typeof(HeatAbnormal)] = new(0, 0),
        [typeof(EverythingWillFreeze)] = new(1, 1, ("Block", 8, 12)),
        [typeof(TrueDjMag)] = new(1, 1),
        [typeof(GenryuuKaiko)] = new(3, 2),
        [typeof(RuleCut)] = new(1, 0),
        [typeof(Uta)] = new(0, 0, ("Damage", 6, 9)),
        [typeof(AscensionToHeaven)] = new(2, 2, ("Damage", 4, 6)),
        [typeof(BassdropFreaks)] = new(1, 1, ("Damage", 8, 10), ("Hits", 3, 3)),
        [typeof(Gumbarlzo)] = new(1, 1, ("Damage", 9, 13)),
        [typeof(Mmmmmmm)] = new(2, 2, ("Damage", 2, 3)),
        [typeof(ImageMaterial)] = new(3, 3, ("Damage", 5, 7)),
        [typeof(SoundChimera)] = new(3, 2),
        [typeof(CapriccioInBlue)] = new(2, 2, ("Payments", 4, 4), ("Bpm", 30, 30), ("TempDex", 3, 3)),
        [typeof(ThroughTheFireAndFlames)] = new(2, 2, ("HpLoss", 6, 8)),
        [typeof(OperationZenithfall)] = new(2, 2, ("Damage", 6, 9)),
        [typeof(YuuakuNoInori)] = new(2, 1),
        [typeof(SnapStop)] = new(1, 1, ("Damage", 0, 0), ("Weak", 1, 2)),
        [typeof(Accelerando)] = new(1, 1, ("Damage", 10, 14), ("Bpm", 35, 45)),
        [typeof(OffBeat)] = new(1, 1, ("Damage", 9, 13)),
        [typeof(FollowPoints)] = new(1, 1, ("Damage", 7, 10)),
        [typeof(DoubleNote)] = new(1, 1, ("Damage", 8, 10)),
        [typeof(CrossScreen)] = new(1, 1, ("Damage", 6, 9)),
        [typeof(KiaiTime)] = new(3, 3),
        [typeof(SliderTick)] = new(1, 1, ("Damage", 2, 3), ("Hits", 6, 6)),
        [typeof(PenLift)] = new(0, 0, ("Block", 4, 7), ("Vigor", 3, 3)),
        [typeof(GripTape)] = new(1, 1, ("Block", 8, 11)),
        [typeof(CountIn)] = new(0, 0, ("Block", 3, 6)),
        [typeof(TempoBrake)] = new(1, 1, ("Block", 16, 20), ("Bpm", 50, 50)),
        [typeof(HitWindow)] = new(1, 1, ("Cards", 2, 3)),
        [typeof(GuideRing)] = new(1, 1, ("Block", 6, 9)),
        [typeof(NewCombo)] = new(0, 0, ("Combo", 100, 150), ("Cards", 2, 3)),
        [typeof(Reupload)] = new(1, 1, ("Damage", 5, 7)),
        [typeof(ChordSnap)] = new(2, 2, ("Damage", 7, 9)),
        [typeof(SliderTail)] = new(1, 1, ("Damage", 9, 13), ("Block", 4, 4)),
        [typeof(SightRead)] = new(1, 1, ("Block", 8, 11)),
        [typeof(PracticeLoop)] = new(1, 1, ("Cards", 1, 2)),
        [typeof(OffsetShift)] = new(1, 1, ("Weak", 1, 2)),
        [typeof(ScorePush)] = new(1, 1, ("Bpm", 20, 30)),
        [typeof(MapEditor)] = new(1, 1),
        [typeof(HitSound)] = new(1, 1, ("Guard", 1, 2)),
        [typeof(MuscleMemory)] = new(1, 0),
        [typeof(HostRotate)] = new(0, 0, ("Cards", 2, 3)),
        [typeof(Spectate)] = new(1, 1, ("Combo", 8, 12)),
        [typeof(Mutual)] = new(1, 1, ("Guard", 5, 8)),
        [typeof(Multiplayer)] = new(2, 2, ("Damage", 15, 20)),
        [typeof(TagCoOp)] = new(3, 2),
        [typeof(Ready)] = new(2, 2, ("Guard", 8, 12), ("Cards", 1, 1)),
        [typeof(Collab)] = new(3, 2, ("Plays", 1, 1)),
        [typeof(StrikePippi)] = new(1, 1, ("Damage", 6, 9)),
        [typeof(DefendPippi)] = new(1, 1, ("Block", 5, 8)),
        [typeof(Combo)] = new(0, 0, ("Damage", 9, 12), ("Combo", 50, 70)),
        [typeof(HandSpeed)] = new(1, 1, ("Bpm", 35, 45), ("Block", 7, 9)),
        [typeof(Jump)] = new(1, 1, ("Damage", 12, 15), ("Vulnerable", 1, 2), ("ComboCost", Jump.LightComboCost, Jump.LightComboCost)),
        [typeof(Warmup)] = new(0, 0, ("Bpm", 20, 30), ("Cards", 1, 1)),
        [typeof(RepeatSlider)] = new(1, 1, ("Damage", 4, 6)),
        [typeof(SpeedChange)] = new(1, 1, ("Bpm", 40, 40), ("Block", 12, 17)),
        [typeof(Replay)] = new(1, 1, ("Block", 5, 8)),
        [typeof(Miss)] = new(0, 0, ("Bpm", 20, 20)),
        [typeof(HighAr)] = new(2, 2, ("Damage", 16, 22)),
        [typeof(Stack)] = new(1, 1, ("Block", 3, 4), ("Times", 3, 3)),
        [typeof(BoxSelect)] = new(1, 1, ("Block", 4, 6), ("Combo", 20, 30)),
        [typeof(global::Pippi.PippiCode.Cards.Stream)] = new(1, 1, ("Damage", 3, 4), ("Hits", 4, 4), ("Combo", 15, 15)),
        [typeof(Opener)] = new(0, 0, ("Damage", 5, 8)),
        [typeof(PenDefense)] = new(1, 1, ("Block", 8, 11), ("Counter", 5, 10)),
        [typeof(Flow)] = new(1, 1, ("Block", 9, 12), ("Cards", 1, 1)),
        [typeof(FullScreenJump)] = new(2, 2, ("Damage", 13, 15)),
        [typeof(BonusPp)] = new(1, 1, ("Block", 7, 10), ("Pp", 10, 15)),
        [typeof(EndingSpike)] = new(0, 0, ("Damage", 5, 8), ("Finish", 15, 20)),
        [typeof(LowAr)] = new(1, 1, ("Block", 7, 10), ("Weak", 1, 1)),
        [typeof(BreakSection)] = new(1, 1, ("Weak", 3, 2)),
        [typeof(FarmPp)] = new(1, 1, ("Damage", 10, 14), ("Pp", 8, 12)),
        [typeof(DeleteBeatmap)] = new(1, 1, ("ExhaustCount", 1, 2), ("Cards", 1, 1)),
        [typeof(BurningHeart)] = new(1, 1, ("Guard", 3, 4)),
        [typeof(Bookmark)] = new(1, 1, ("Hit", 1, 2)),
        [typeof(Burst)] = new(1, 1, ("Step", 2, 3)),
        [typeof(Doubletap)] = new(1, 1),
        [typeof(BpFifty)] = new(1, 1, ("Pp", 3, 4)),
        [typeof(EzPower)] = new(1, 0),
        [typeof(FingerSwitch)] = new(1, 1, ("Damage", 5, 7)),
        [typeof(PenPry)] = new(1, 1, ("Damage", 8, 12)),
        [typeof(ComboX2)] = new(1, 1),
        [typeof(SongSelect)] = new(1, 0, ("Cards", 2, 2)),
        [typeof(AddToCollection)] = new(0, 0, ("RetainCount", 1, 2)),
        [typeof(SlashAlt)] = new(1, 1, ("Cards", 2, 3)),
        [typeof(RestSlider)] = new(1, 1, ("Guard", 1, 2)),
        [typeof(SideToSide)] = new(1, 1, ("Damage", 18, 24)),
        [typeof(AimLock)] = new(2, 1),
        [typeof(Overaim)] = new(2, 2, ("Damage", 32, 48), ("Splash", 16, 24), ("Recoil", 8, 8)),
        [typeof(SalvageCombo)] = new(1, 1, ("Block", 7, 11)),
        [typeof(SkipIntro)] = new(2, 1),
        [typeof(KeySequence)] = new(1, 1, ("Guard", 5, 7)),
        [typeof(BackhandFlick)] = new(2, 1),
        [typeof(MapBounty)] = new(1, 1, ("Damage", 12, 18)),
        [typeof(Fingerlock)] = new(1, 1, ("Damage", 8, 8), ("StrengthLoss", 3, 4)),
        [typeof(WaitForApproach)] = new(2, 2, ("Damage", 14, 18), ("Charge", 12, 16)),
        [typeof(Supporter)] = new(1, 1, ("Percent", 15, 25)),
        [typeof(CampOvertime)] = new(1, 1, ("Cards", 2, 3), ("Discount", 20, 20)),
        [typeof(HitThreeHundred)] = new(1, 1, ("Block", 8, 12), ("Heal", 3, 3)),
        [typeof(ComboBreak)] = new(1, 1, ("Threshold", 120, 90)),
        [typeof(DaidaiGenome)] = new(1, 1, ("Damage", 12, 16)),
        [typeof(CycleHit)] = new(1, 1, ("Vulnerable", 2, 3), ("Weak", 2, 3)),
        [typeof(SaveMe)] = new(1, 0, ("Block", 45, 45)),
        [typeof(AiNoSukima)] = new(1, 1, ("Hit", 6, 8)),
        [typeof(EasyMod)] = new(2, 1),
        [typeof(NoFailMod)] = new(1, 1, ("Turns", 2, 3)),
        [typeof(HalfTimeMod)] = new(1, 1, ("Reduction", 2, 3)),
        [typeof(HardRockMod)] = new(2, 2, ("Vulnerable", 2, 3), ("Damage", 20, 24)),
        [typeof(HiddenMod)] = new(3, 3),
        [typeof(FlashlightMod)] = new(2, 2, ("Bpm", 250, 200)),
        [typeof(DoubleTimeMod)] = new(1, 1, ("Bpm", 60, 90), ("BonusHits", 1, 2)),
        [typeof(NightcoreMod)] = new(1, 1, ("Bpm", 120, 120), ("ReturnBpm", 180, 210)),
        [typeof(SuddenDeathMod)] = new(2, 2, ("Frail", 3, 2), ("Combo", 0, 0)),
        [typeof(PerfectMod)] = new(2, 2),
        [typeof(RelaxMod)] = new(3, 3, ("Energy", 5, 6)),
        [typeof(AutopilotMod)] = new(1, 0),
        [typeof(AutoMod)] = new(3, 3, ("Cards", 3, 4)),
        [typeof(CinemaMod)] = new(2, 2, ("Block", 12, 18)),
        [typeof(SpunOutMod)] = new(1, 1, ("Hit", 5, 8)),
        [typeof(TouchDeviceMod)] = new(2, 2, ("Damage", 8, 8), ("Taps", 4, 5)),
        [typeof(ModForm)] = new(2, 2),
        [typeof(CommunityRhythmGame)] = new(2, 1),
        [typeof(PpRework)] = new(2, 1),
        [typeof(Composure)] = new(1, 1, ("Bpm", 5, 10), ("Combo", 5, 10), ("Pp", 15, 15)),
        [typeof(NumberOne)] = new(1, 1, ("Hit", 12, 18)),
        [typeof(SeeYouNextTime)] = new(1, 1, ("Recovery", 24, 36)),
        [typeof(TheBigBlack)] = new(3, 3, ("Damage", 3, 3), ("Hits", 7, 9)),
        [typeof(FreedomDive)] = new(3, 2),
        [typeof(HarumachiClover)] = new(3, 3, ("Plays", 1, 1), ("Turns", 3, 4)),
        [typeof(Tsukinami)] = new(1, 0),
        [typeof(TheUnforgiving)] = new(2, 1),
        [typeof(YomiYori)] = new(2, 2, ("Damage", 28, 36)),
        [typeof(GalaxyCollapse)] = new(3, 2),
        [typeof(Ooparts)] = new(2, 2, ("Damage", 9, 13), ("Times", 2, 3)),
        [typeof(DiscoPrince)] = new(0, 0, ("Heal", 4, 5)),
        [typeof(SidetrackedDay)] = new(1, 1, ("ExhaustCount", 1, 2)),
        [typeof(MyLove)] = new(1, 1, ("Block", 4, 4), ("PerChange", 2, 3)),
        [typeof(FuriosoMelodia)] = new(3, 3, ("Cards", 3, 4), ("Plays", 2, 2)),
        [typeof(StreamAttack)] = new(1, 1, ("Divisor", 25, 25), ("HitDamage", 10, 13)),
        [typeof(Vibro)] = new(1, 1),
    };

    internal IEnumerable<DynamicVar> Create(IEnumerable<DynamicVar> normal)
    {
        var vars = normal.ToDictionary(v => v.Name);
        foreach (var (name, amount, _) in values)
        {
            if (vars.TryGetValue(name, out var v)) v.BaseValue = amount;
            else vars.Add(name, name switch
            {
                "Damage" => new DamageVar(amount, ValueProp.Move),
                "Block" => new GrowthBlockVar(amount),
                "Cards" => new CardsVar((int)amount),
                "Energy" => new EnergyVar((int)amount),
                "Splash" => new DamageVar(name, amount, MegaCrit.Sts2.Core.ValueProps.ValueProp.Move),
                _ => new DynamicVar(name, amount)
            });
        }
        return vars.Values;
    }

    internal void Upgrade(PippiCard card, bool changeCost = true)
    {
        int heldDamage = (card as WaitForApproach)?.HeldDamage ?? 0;
        if (changeCost && upgradedCost != cost) card.EnergyCost.UpgradeBy(upgradedCost - cost);
        foreach (var (name, amount, upgraded) in values)
            if (upgraded != amount) card.DynamicVars[name].UpgradeValueBy(upgraded - amount);
        if (card is Vibro) card.AddKeyword(CardKeyword.Innate);
        if (card is WaitForApproach approach && approach.HeldDamage != heldDamage)
            card.DynamicVars.Damage.UpgradeValueBy(approach.HeldDamage - heldDamage);
        if (card.Light && card is (NoTitle or SalvageCombo or MapEditor))
        {
            card.RemovePrintedKeyword(PippiCard.Delete);
            card.AddKeyword(CardKeyword.Exhaust);
        }
        if (card is TrueDjMag || (card is NoTitle && !card.Light) || (card is CapriccioInBlue && card.Light))
            card.RemovePrintedExhaust();
        if (card is MouIiKai or HeatAbnormal or Doubletap || card.Light && card is (ComboX2 or ThroughTheFireAndFlames or KiaiTime)) card.AddKeyword(CardKeyword.Retain);
        if (card is HiddenMod { GeneratedByModForm: false } or ScoreV2Mod { GeneratedByModForm: false }) card.RemoveKeyword(CardKeyword.Ethereal);
    }
}
