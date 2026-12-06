using BaseLib.Abstracts;
using BaseLib.Patches.Content;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Ascension;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Encounters;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.MonsterMoves;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.ValueProps;
using Pippi.PippiCode.Character;
using Pippi.PippiCode.Difficulty;

namespace Pippi.PippiCode.Monsters;

public sealed class DrumBeastPair : PippiFirstActEncounter
{
    [CustomEnum] public static EncounterTag Drums = default;
    public override bool IsWeak => true;
    public override IEnumerable<EncounterTag> Tags => [Drums];
    public override IEnumerable<MonsterModel> AllPossibleMonsters =>
        [ModelDb.Monster<RedDrumBeast>(), ModelDb.Monster<BlueDrumBeast>()];
    protected override IReadOnlyList<(MonsterModel, string?)> GenerateMonsters() =>
        [(ModelDb.Monster<RedDrumBeast>().ToMutable(), null),
         (ModelDb.Monster<BlueDrumBeast>().ToMutable(), null)];
}

public abstract class DrumBeast : CustomMonsterModel
{
    protected static bool Whitecar => PippiChallengeModes.Whitecar(RunManager.Instance.DebugOnlyGetState());
    protected static bool Deadly => AscensionHelper.HasAscension(AscensionLevel.DeadlyEnemies);
    internal bool Medley {get;set;}
    internal bool Festival {get;set;}
    internal int Gain => Festival ? HiveActor.R.DrumGain : DrumRules.Strength;
    protected int Single => Medley?RhythmMonster.Rules.Hit(13,19):Festival ? HiveActor.R.DrumTap(this is BlueDrumBeast) : DrumRules.Single(LightMode.Current, Deadly);
    public override int MinInitialHp => Medley?RhythmMonster.Rules.Hp(45,82):Festival ? HiveActor.R.DrumHp(this is BlueDrumBeast) : DrumRules.Health(this is BlueDrumBeast, LightMode.Current,
        AscensionHelper.HasAscension(AscensionLevel.ToughEnemies));
    public override int MaxInitialHp => MinInitialHp;
    public override bool HasDeathSfx => false;
    public override bool ShouldFadeAfterDeath => false;
    public override float DeathAnimLengthOverride => .86f;

    // A drum roll is one native multi-hit attack. The callback runs once per
    // actual strike, including when multiple players receive the same beat.
    internal bool InSequence {get;private set;}
    protected async Task Strike(IReadOnlyList<Creature> targets, string kind, int damage, int hits = 1)
    {
        int beat = 0;
        InSequence=hits>1;
        PaintedMonsterView.Motion previous = default;
        try
        {
            await DamageCmd.Attack(damage).FromMonster(this).WithNoAttackerAnim().WithHitCount(hits)
                .AfterAttackerAnim(async () =>
                {
                    string pose = kind == "kat" ? (beat % 2 == 0 ? "left" : "right") : kind;
                    previous = await PaintedMonsterView.WindUp(this, pose, targets, ++beat, hits);
                    previous.Contact();
                }).Execute(null);
        }
        finally { InSequence=false;previous.EndSequence();await previous.Recover(); }
    }
}

public sealed class RedDrumBeast : DrumBeast
{
    public override string CustomVisualPath => MainFile.ResPath + "/scenes/monsters/red_drum_beast.tscn";
    private int Heavy => Festival ? HiveActor.R.Hit(15,20) : DrumRules.Heavy(LightMode.Current, Deadly);

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var don = new MoveState(DrumRules.Don, t => Strike(t, "don", Single), new SingleAttackIntent(Single));
        var gather = new MoveState(DrumRules.Gather, Gather, new BuffIntent());
        var big = Whitecar
            ? new MoveState(DrumRules.BigDon, BigDon, new SingleAttackIntent(Heavy), new BuffIntent())
            : new MoveState(DrumRules.BigDon, BigDon, new SingleAttackIntent(Heavy));
        don.FollowUpState = gather;
        gather.FollowUpState = big;
        big.FollowUpState = don;
        return new MonsterMoveStateMachine([don, gather, big], don);
    }

    private async Task Strengthen()
    {
        if (Creature.IsAlive)
            await PowerCmd.Apply<StrengthPower>(new ThrowingPlayerChoiceContext(), Creature, Gain, Creature, null);
    }

    private async Task Gather(IReadOnlyList<Creature> _)
    {
        var motion = await PaintedMonsterView.WindUp(this, "gather", []);
        try
        {
            motion.Contact();
            await Strengthen();
        }
        finally { await motion.Recover(); }
    }

    private async Task BigDon(IReadOnlyList<Creature> targets)
    {
        await Strike(targets, "big", Heavy);
        if (Whitecar) await Strengthen();
    }
}

public sealed class BlueDrumBeast : DrumBeast
{
    public override string CustomVisualPath => MainFile.ResPath + "/scenes/monsters/blue_drum_beast.tscn";
    private int Kat => Medley?RhythmMonster.Rules.Hit(7,9):Festival ? HiveActor.R.Hit(5,6) : DrumRules.KatDamage(Deadly);
    private static int Hits => DrumRules.KatCount(Whitecar);

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var brace = new MoveState(DrumRules.Brace, Brace, new DefendIntent());
        var kats = new MoveState(DrumRules.Kats, t => Strike(t, "kat", Kat, Hits), new MultiAttackIntent(Kat, () => Hits));
        var rim = new MoveState(DrumRules.Rim, t => Strike(t, "rim", Single), new SingleAttackIntent(Single));
        var afterRim = new ConditionalBranchState("AFTER_RIM");
        var coin = new RandomBranchState("BRACE_OR_RIM");
        brace.FollowUpState = kats;
        kats.FollowUpState = rim;
        rim.FollowUpState = afterRim;
        // Only a rim following the regular Kat Kat gets a coin toss. This
        // also covers a forced opening rim and ignores a DT/NC bonus brace.
        afterRim.AddState(coin, () => MoveStateMachine?.StateLog is { Count: >= 2 } log && log[^2] == kats);
        afterRim.AddState(brace, () => true);
        coin.AddBranch(brace, MoveRepeatType.CanRepeatForever);
        coin.AddBranch(rim, MoveRepeatType.CanRepeatForever);
        return new MonsterMoveStateMachine([brace, kats, rim, afterRim, coin], Festival ? rim : brace);
    }

    private async Task Brace(IReadOnlyList<Creature> _)
    {
        var allies = Creature.CombatState!.Enemies.Where(c => c.IsAlive).ToArray();
        var motion = await PaintedMonsterView.WindUp(this, "brace", allies);
        try
        {
            motion.Contact();
            foreach (var ally in allies)
                await CreatureCmd.GainBlock(ally, Medley?RhythmMonster.Rules.Tier(10,14):Festival ? HiveActor.R.DrumBlock : DrumRules.Block(LightMode.Current), ValueProp.Move, null, fast: true);
        }
        finally { await motion.Recover(); }
    }
}
