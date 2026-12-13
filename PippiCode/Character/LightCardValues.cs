using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using Pippi.PippiCode.Cards;

namespace Pippi.PippiCode.Character;

internal sealed class LightCardValues(int cost, int upgradedCost, params (string Name, decimal Base, decimal Upgraded)[] values)
{
    internal int Cost => cost;
    internal static readonly IReadOnlyDictionary<Type, LightCardValues> All = new Dictionary<Type, LightCardValues>
    {
        [typeof(SnapStop)] = new(1, 1, ("Damage", 10, 13), ("Block", 5, 7)),
        [typeof(Accelerando)] = new(1, 1, ("Damage", 11, 14), ("Bpm", 20, 30)),
        [typeof(OffBeat)] = new(1, 1, ("Damage", 11, 15), ("Weak", 1, 2)),
        [typeof(FollowPoints)] = new(1, 1, ("Damage", 10, 14), ("Cards", 1, 1)),
        [typeof(DoubleNote)] = new(1, 1, ("Damage", 11, 14)),
        [typeof(CrossScreen)] = new(1, 1, ("Damage", 8, 11), ("Combo", 10, 15)),
        [typeof(KiaiTime)] = new(2, 2, ("Damage", 32, 42)),
        [typeof(SliderTick)] = new(0, 0, ("Damage", 4, 6)),
        [typeof(PenLift)] = new(0, 0, ("Block", 8, 12)),
        [typeof(GripTape)] = new(1, 1, ("Block", 8, 11)),
        [typeof(CountIn)] = new(1, 1, ("Block", 8, 11), ("Cards", 1, 2)),
        [typeof(TempoBrake)] = new(1, 1, ("Block", 14, 19), ("Bpm", 20, 20)),
        [typeof(HitWindow)] = new(1, 1, ("Cards", 3, 4)),
        [typeof(GuideRing)] = new(1, 1, ("Vulnerable", 1, 2), ("Block", 7, 10)),
        [typeof(NewCombo)] = new(0, 0, ("Combo", 25, 40), ("Bpm", 15, 20)),
        [typeof(Reupload)] = new(1, 1, ("Damage", 8, 10)),
        [typeof(ChordSnap)] = new(2, 2, ("Damage", 10, 13)),
        [typeof(SliderTail)] = new(1, 1, ("Damage", 11, 15), ("Block", 5, 6)),
        [typeof(SightRead)] = new(1, 1, ("Block", 9, 12)),
        [typeof(PracticeLoop)] = new(1, 1, ("Cards", 1, 2)),
        [typeof(OffsetShift)] = new(1, 1, ("Weak", 1, 2), ("Vulnerable", 1, 2)),
        [typeof(ScorePush)] = new(0, 0, ("Bpm", 45, 65)),
        [typeof(MapEditor)] = new(1, 1, ("Block", 6, 8), ("Edits", 1, 2)),
        [typeof(HitSound)] = new(1, 1, ("Guard", 2, 3)),
        [typeof(MuscleMemory)] = new(1, 1, ("Bpm", 25, 35)),
        [typeof(HostRotate)] = new(0, 0, ("Cards", 2, 3)),
        [typeof(Spectate)] = new(1, 1, ("Combo", 10, 10), ("Guard", 2, 3)),
        [typeof(Mutual)] = new(1, 1, ("Guard", 5, 8)),
        [typeof(Multiplayer)] = new(2, 2, ("Damage", 15, 20)),
        [typeof(TagCoOp)] = new(3, 2),
        [typeof(Ready)] = new(2, 2, ("Guard", 8, 12), ("Cards", 1, 1)),
        [typeof(Collab)] = new(3, 2, ("Plays", 1, 1)),
        [typeof(StrikePippi)] = new(1, 1, ("Damage", 6, 9)),
        [typeof(DefendPippi)] = new(1, 1, ("Block", 5, 8)),
        [typeof(Combo)] = new(0, 0, ("Damage", 9, 12), ("Combo", 50, 70)),
        [typeof(HandSpeed)] = new(1, 1, ("Bpm", 35, 45), ("Block", 7, 9)),
        [typeof(Jump)] = new(1, 1, ("Damage", 11, 15), ("Combo", 15, 15), ("Vulnerable", 1, 2)),
        [typeof(Warmup)] = new(0, 0, ("Bpm", 15, 25), ("Cards", 1, 1)),
        [typeof(RepeatSlider)] = new(1, 1, ("Damage", 5, 8), ("Hits", 2, 2)),
        [typeof(SpeedChange)] = new(2, 2, ("Bpm", 45, 60), ("Block", 9, 12)),
        [typeof(Replay)] = new(1, 1, ("Bpm", 15, 25)),
        [typeof(Miss)] = new(1, 1, ("Bpm", 15, 25), ("Energy", 1, 1)),
        [typeof(HighAr)] = new(2, 2, ("Damage", 20, 24), ("Vulnerable", 1, 2)),
        [typeof(Stack)] = new(1, 1, ("Times", 3, 4)),
        [typeof(BoxSelect)] = new(1, 1, ("Block", 8, 11), ("Combo", 15, 20), ("ExhaustCount", 1, 2)),
        [typeof(global::Pippi.PippiCode.Cards.Stream)] = new(1, 1, ("Damage", 4, 4), ("Hits", 4, 5), ("Combo", 5, 5)),
        [typeof(Opener)] = new(0, 0, ("Damage", 6, 9)),
        [typeof(PenDefense)] = new(1, 1, ("Block", 8, 11), ("Combo", 20, 20)),
        [typeof(Flow)] = new(1, 1, ("Block", 6, 9), ("Cards", 2, 2)),
        [typeof(FullScreenJump)] = new(2, 2, ("Damage", 12, 16)),
        [typeof(BonusPp)] = new(1, 1, ("Block", 6, 8), ("Cards", 1, 1), ("Pp", 12, 18)),
        [typeof(EndingSpike)] = new(0, 0, ("Damage", 18, 24)),
        [typeof(LowAr)] = new(1, 1, ("Block", 7, 10), ("Weak", 1, 1)),
        [typeof(BreakSection)] = new(2, 2, ("Block", 15, 20)),
        [typeof(FarmPp)] = new(1, 1, ("Damage", 20, 24), ("Pp", 7, 10)),
        [typeof(DeleteBeatmap)] = new(1, 1, ("Block", 5, 7), ("ExhaustCount", 1, 2), ("Cards", 1, 2)),
        [typeof(BurningHeart)] = new(1, 1, ("Block", 6, 9), ("Bpm", 15, 15), ("Combo", 20, 20)),
        [typeof(Bookmark)] = new(2, 2, ("Block", 6, 9), ("Cards", 1, 1), ("Percent", 25, 35)),
        [typeof(Burst)] = new(1, 1, ("Hits", 5, 7)),
        [typeof(Doubletap)] = new(1, 1, ("Block", 6, 10)),
        [typeof(BpFifty)] = new(1, 1, ("Pp", 2, 3), ("Cap", 18, 27)),
        [typeof(EzPower)] = new(1, 0),
        [typeof(FingerSwitch)] = new(1, 1, ("Damage", 7, 7), ("Hits", 4, 5)),
        [typeof(PenPry)] = new(1, 1, ("Percent", 50, 70)),
        [typeof(ComboX2)] = new(2, 2, ("Damage", 13, 16), ("Splash", 13, 16), ("Combo", 30, 30), ("Bpm", 15, 15)),
        [typeof(SongSelect)] = new(1, 1, ("Bpm", 15, 25)),
        [typeof(AddToCollection)] = new(0, 0, ("RetainCount", 1, 2)),
        [typeof(SlashAlt)] = new(1, 1, ("Times", 1, 2)),
        [typeof(RestSlider)] = new(2, 2, ("Buffer", 1, 2), ("Bpm", 20, 20)),
        [typeof(SideToSide)] = new(1, 1, ("Damage", 16, 20), ("Combo", 20, 30)),
        [typeof(AimLock)] = new(2, 1, ("Damage", 16, 16)),
        [typeof(Overaim)] = new(2, 2, ("Damage", 30, 36), ("Splash", 18, 24), ("Recoil", 12, 8)),
        [typeof(SalvageCombo)] = new(1, 1, ("Block", 8, 11), ("Cap", 14, 18)),
        [typeof(SkipIntro)] = new(1, 0),
        [typeof(KeySequence)] = new(1, 1, ("Energy", 1, 1), ("Cards", 1, 2)),
        [typeof(BackhandFlick)] = new(2, 1),
        [typeof(MapBounty)] = new(1, 1, ("Damage", 15, 20), ("Turns", 3, 4), ("Pp", 20, 30)),
        [typeof(Fingerlock)] = new(1, 1, ("Damage", 10, 10), ("StrengthLoss", 3, 6)),
        [typeof(WaitForApproach)] = new(2, 2, ("Damage", 15, 20), ("Charge", 15, 20)),
        [typeof(Supporter)] = new(1, 1, ("Percent", 15, 25)),
        [typeof(CampOvertime)] = new(1, 1, ("Cards", 2, 3), ("Discount", 20, 30)),
        [typeof(HitThreeHundred)] = new(1, 1, ("Block", 9, 12), ("Cards", 1, 1), ("Heal", 3, 5)),
        [typeof(ComboBreak)] = new(1, 1, ("Cards", 2, 3), ("Combo", 60, 80), ("Energy", 1, 1)),
        [typeof(DaidaiGenome)] = new(1, 1, ("Damage", 18, 24)),
        [typeof(CycleHit)] = new(2, 2, ("Percent", 35, 50), ("Turns", 3, 3)),
        [typeof(SaveMe)] = new(0, 0, ("Block", 7, 10), ("Cards", 1, 1)),
        [typeof(AiNoSukima)] = new(1, 1, ("Plays", 4, 6), ("Bpm", 5, 5)),
        [typeof(EasyMod)] = new(2, 1),
        [typeof(NoFailMod)] = new(1, 0, ("Cards", 0, 0)),
        [typeof(HalfTimeMod)] = new(2, 2, ("Hits", 2, 3)),
        [typeof(HardRockMod)] = new(2, 2, ("Vulnerable", 1, 1), ("Damage", 20, 24)),
        [typeof(HiddenMod)] = new(2, 2),
        [typeof(FlashlightMod)] = new(3, 3, ("Bpm", 60, 45), ("Damage", 2, 2), ("Hits", 4, 4)),
        [typeof(DoubleTimeMod)] = new(1, 1, ("Cards", 1, 1)),
        [typeof(NightcoreMod)] = new(3, 2),
        [typeof(SuddenDeathMod)] = new(2, 2, ("Combo", 40, 65), ("Frail", 3, 2)),
        [typeof(PerfectMod)] = new(2, 2),
        [typeof(RelaxMod)] = new(2, 2, ("Cards", 2, 3)),
        [typeof(AutopilotMod)] = new(1, 1, ("Bonus", 3, 4)),
        [typeof(AutoMod)] = new(4, 4, ("Cards", 4, 5)),
        [typeof(CinemaMod)] = new(2, 1, ("Block", 14, 14)),
        [typeof(SpunOutMod)] = new(3, 3),
        [typeof(TouchDeviceMod)] = new(2, 2, ("Taps", 4, 4), ("Damage", 10, 12)),
        [typeof(ModForm)] = new(3, 2),
        [typeof(CommunityRhythmGame)] = new(3, 2),
        [typeof(PpRework)] = new(1, 0),
        [typeof(Composure)] = new(1, 1, ("Bpm", 60, 80), ("Combo", 100, 140), ("Pp", 50, 75)),
        [typeof(NumberOne)] = new(1, 1, ("InitialCombo", 30, 45), ("Combo", 10, 15)),
        [typeof(SeeYouNextTime)] = new(1, 1, ("Recovery", 6, 8)),
        [typeof(TheBigBlack)] = new(3, 3, ("Damage", 3, 3), ("Hits", 7, 9)),
        [typeof(FreedomDive)] = new(6, 4, ("Discount", 1, 1)),
        [typeof(HarumachiClover)] = new(3, 3, ("Plays", 1, 1), ("Turns", 3, 4)),
        [typeof(Tsukinami)] = new(1, 1),
        [typeof(TheUnforgiving)] = new(2, 1),
        [typeof(YomiYori)] = new(2, 2, ("Damage", 52, 75)),
        [typeof(GalaxyCollapse)] = new(3, 2),
        [typeof(Ooparts)] = new(2, 2, ("Damage", 9, 13), ("Times", 2, 3)),
        [typeof(DiscoPrince)] = new(0, 0, ("Heal", 5, 8)),
        [typeof(SidetrackedDay)] = new(1, 1, ("Block", 6, 8), ("Artifact", 1, 2)),
        [typeof(MyLove)] = new(1, 1, ("Block", 2, 2), ("Times", 5, 7)),
        [typeof(FuriosoMelodia)] = new(3, 3, ("Cards", 3, 4), ("Plays", 2, 2)),
        [typeof(StreamAttack)] = new(1, 1, ("Divisor", 20, 20), ("HitDamage", 10, 13)),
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
                "Cards" => new CardsVar((int)amount),
                "Splash" => new DamageVar(name, amount, MegaCrit.Sts2.Core.ValueProps.ValueProp.Move),
                _ => new DynamicVar(name, amount)
            });
        }
        return vars.Values;
    }

    internal void Upgrade(PippiCard card)
    {
        int heldDamage = (card as WaitForApproach)?.HeldDamage ?? 0;
        if (upgradedCost != cost) card.EnergyCost.UpgradeBy(upgradedCost - cost);
        foreach (var (name, amount, upgraded) in values)
            if (upgraded != amount) card.DynamicVars[name].UpgradeValueBy(upgraded - amount);
        if (card is BreakSection or DoubleTimeMod or Tsukinami or Vibro) card.AddKeyword(CardKeyword.Innate);
        if (card is WaitForApproach approach && approach.HeldDamage != heldDamage)
            card.DynamicVars.Damage.UpgradeValueBy(approach.HeldDamage - heldDamage);
        if (card is Miss) card.RemovePrintedExhaust();
        if (card is HiddenMod { GeneratedByModForm: false }) card.RemoveKeyword(CardKeyword.Ethereal);
    }
}
