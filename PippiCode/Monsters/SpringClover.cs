using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using Pippi.PippiCode.Powers;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;

namespace Pippi.PippiCode.Monsters;

public sealed class SpringClover : RhythmMonster
{
    protected override string Art => "clover";
    public override int MinInitialHp => Rules.Hp(68,81);
    private int leaves = 4;
    public override async Task AfterAddedToRoom()
    {
        await base.AfterAddedToRoom();
        await PowerCmd.Apply<CloverBloomPower>(Context(),Creature,1,Creature,null);
    }
    internal override int Count => leaves;

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var jump = new MoveState("LEAP_MOVE",t => Main(() => ExtraLeap(t)),One(Rules.Hit(7,8)));
        var pair = new MoveState("HOPS_MOVE",t => Main(() => Attack(t,"hop",Rules.Hit(5,6),2,
            i => i == 0 ? "hop" : "hop_back")),Many(Rules.Hit(5,6),() => 2));
        var wind = new MoveState("WINDUP_MOVE",_ => Main(() =>
            Gesture("wind",[],() => Strength(Creature,Rules.CloverStrength))),new BuffIntent());
        AttackIntent finish = Rules.White ? Many(Rules.Finale,() => Rules.FinaleHits) : One(Rules.Finale);
        var finale = new MoveState("FINALE_MOVE",Finale,finish);
        return Loop(jump,pair,wind,finale);
    }

    internal Task ExtraLeap(IReadOnlyList<Creature> targets) => Attack(targets,"leap",Rules.Hit(7,8));

    private async Task Main(Func<Task> action)
    {
        await action();
        if (!Creature.IsAlive) return;
        leaves = Math.Max(0,leaves-1);
        Sync(Stage);
    }

    private async Task Finale(IReadOnlyList<Creature> targets)
    {
        await Main(() => Attack(targets,"finale",Rules.Finale,Rules.FinaleHits,
            i => i == 0 ? "finale" : "finale_back"));
        if (!Creature.IsAlive || !targets.Any(c => c.IsAlive)) return;
        await Gesture("wither",[],() => Task.CompletedTask);
        if (Creature.IsAlive) await CreatureCmd.Escape(Creature);
    }
}

public sealed class CloverBloomPower : PippiPower
{
    public override PowerType Type=>PowerType.Buff;
    public override PowerStackType StackType=>PowerStackType.Single;
    public override string CustomPackedIconPath=>MainFile.ResPath+"/images/powers/harumachi_clover_power.png";
    public override string CustomBigIconPath=>CustomPackedIconPath;
    protected override IEnumerable<DynamicVar> CanonicalVars=>[new DynamicVar("Turns",4)];
    protected override string SmartDescriptionLocKey
    {
        get {
            if(IsMutable && Owner?.Monster is SpringClover clover){
                DynamicVars["Turns"].BaseValue=clover.Count;
                if(clover.Count==1)return Id.Entry+".last";
            }
            return base.SmartDescriptionLocKey;
        }
    }
}
