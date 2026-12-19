using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;

namespace Pippi.PippiCode.Monsters;

public sealed class GhostCursor : HiveEliteActor
{
    protected override string Art => "cursor";
    public override int MinInitialHp => Values.CursorHp;
    private Dictionary<ulong,int> leaks=new();
    protected override void DeepCloneFields(){base.DeepCloneFields();leaks=new();}
    protected override int Progress => IsMutable && Creature.CombatState!=null
        ? leaks.GetValueOrDefault(LocalContext.GetMe(CombatState)?.NetId??0) : 0;

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var point = new MoveState("POINT_MOVE", async t=>{
            await Play(t,"point",Values.Point,1);
            if(Creature.IsAlive)await Rule<ReplayComboPower>();
        },One(Values.Point));
        var stream = new MoveState("STREAM_MOVE", async t=>{
            leaks.Clear();
            await Play(t,"stream",Values.Stream,Values.StreamHits);
            if(Creature.IsAlive)await RemoveRule<ReplayComboPower>();
            Sync(Stage);
        },Many(Values.Stream,()=>Values.StreamHits));
        var finale = new MoveState("FINALE_MOVE", Finish, Many(Values.Tap,()=>Values.FinaleHits(Progress)));
        var echo = new MoveState("ECHO_MOVE",t=>Play(t,"point",Values.Point,1),One(Values.Point));
        point.FollowUpState=stream;stream.FollowUpState=finale;finale.FollowUpState=point;
        return new MonsterMoveStateMachine([point,stream,finale,echo],point);
    }

    private async Task Play(IReadOnlyList<Creature> targets,string move,int damage,int hits)
    {
        try {
            await Attack(targets,move,damage,hits,i=>move+(i+1),results=>{
                if(move!="stream")return;
                foreach(var hit in results)
                    if(hit.UnblockedDamage>0 && hit.Receiver.Player is { } player)
                        leaks[player.NetId]=leaks.GetValueOrDefault(player.NetId)+1;
            });
        }
        finally { Stage?.Call("end_run"); }
    }

    private async Task Finish(IReadOnlyList<Creature> targets)
    {
        // Share the first two hits. For each extra beat target only the players who missed it.
        var beats=new List<Part>{new(Values.Tap,2,"finale#")};
        for(int i=1;i<=Values.StreamHits;i++){
            var hit=targets.Where(c=>c.Player!=null && leaks.GetValueOrDefault(c.Player.NetId)>=i).ToArray();
            if(hit.Length>0)beats.Add(new(Values.Tap,1,"finale#",hit));
        }
        try { await Volley(targets,beats.ToArray()); }
        finally { Stage?.Call("end_run");leaks.Clear();Sync(Stage); }
    }
}
