using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.MonsterMoves;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;

namespace Pippi.PippiCode.Monsters;

public sealed class BeatMouse : RhythmMonster
{
    protected override string Art => "mouse";
    public override int MinInitialHp => Rules.Hp(22,26);
    protected override MonsterMoveStateMachine GenerateMoveStateMachine() => Loop(
        new MoveState("KEEP_MOVE", Keep, One(Rules.Hit(4,5)), new DefendIntent()),
        new MoveState("STAMP_MOVE", t => Attack(t,"stamp",Rules.Hit(7,8)), One(Rules.Hit(7,8))));

    private async Task Keep(IReadOnlyList<Creature> targets)
    {
        await Attack(targets,"keep",Rules.Hit(4,5));
        if (!Creature.IsAlive) return;
        var others = Friends().Where(c => c != Creature).ToArray();
        // Native encounter order is left to right. OrderBy preserves exact ties.
        Creature[] guard = others.Length == 0 ? [Creature] : Rules.White ? others :
            [others.OrderBy(c => (decimal)c.CurrentHp / c.MaxHp).First()];
        await Gesture("cover",guard,async () =>
        {
            foreach (var c in guard) await Block(c,Rules.Tier(4,5));
        });
    }
}

public sealed class WhistleBird : RhythmMonster
{
    protected override string Art => "bird";
    public override int MinInitialHp => Rules.Hp(20,24);
    internal override bool WillSupport(Creature target) => NextMove.Id == "WHISTLE_MOVE";

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var whistle = new MoveState("WHISTLE_MOVE", Whistle, new BuffIntent());
        var peck = new MoveState("PECK_MOVE", t => Attack(t,"peck",Rules.Hit(5,6)), One(Rules.Hit(5,6)));
        var after = new ConditionalBranchState("AFTER_PECK");
        whistle.FollowUpState = peck;
        peck.FollowUpState = after;
        after.AddState(whistle, () => MoveStateMachine?.StateLog is { Count: >= 2 } log && log[^2] == peck);
        after.AddState(peck, () => true);
        return new MonsterMoveStateMachine([whistle,peck,after],whistle);
    }

    private Task Whistle(IReadOnlyList<Creature> _)
    {
        var team = Friends();
        return Gesture("whistle",team,async () =>
        {
            BeginSupport();
            await PowerCmd.Apply<StrengthPower>(Context(),team,Rules.Support,Creature,null);
        });
    }
}

public sealed class ClapMonkey : RhythmMonster
{
    protected override string Art => "monkey";
    public override int MinInitialHp => Rules.Hp(23,27);

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var clap = new MoveState("CLAP_MOVE", t => Attack(t,"clap",Rules.Hit(5,6)), One(Rules.Hit(5,6)));
        var twice = new MoveState("DOUBLE_MOVE", t => Attack(t,"clap",Rules.Hit(2,3),Rules.DoubleHits,
            i => i == 0 ? "overhead" : i == 1 ? "down" : "encore"), Many(Rules.Hit(2,3), () => Rules.DoubleHits));
        var next = new RandomBranchState("AFTER_DOUBLE");
        next.AddBranch(clap,MoveRepeatType.CanRepeatForever);
        next.AddBranch(twice,2);
        clap.FollowUpState = twice;
        twice.FollowUpState = next;
        return new MonsterMoveStateMachine([clap,twice,next],clap);
    }
}

public sealed class CymbalClam : RhythmMonster
{
    protected override string Art => "clam";
    public override int MinInitialHp => Rules.Hp(25,29);
    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var open = Rules.White
            ? new MoveState("OPEN_MOVE",Open,new DefendIntent(),new BuffIntent())
            : new MoveState("OPEN_MOVE",Open,new DefendIntent());
        var crash = new MoveState("CRASH_MOVE",t => Attack(t,"crash",Rules.Hit(9,12)),One(Rules.Hit(9,12)));
        return Loop(open,crash);
    }

    private Task Open(IReadOnlyList<Creature> _) => Gesture("open",[],async () =>
    {
        await Block(Creature,Rules.Tier(5,6));
        if (Rules.White) await PowerCmd.Apply<VigorPower>(Context(),Creature,2,Creature,null);
    });
}
