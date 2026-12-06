using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using MegaCrit.Sts2.Core.Nodes.Vfx;
using PippiCharacter = Pippi.PippiCode.Character.Pippi;

namespace Pippi.PippiCode.Monsters;

public sealed class GhostCursor : HiveEliteActor
{
    protected override string Art => "cursor";
    public override int MinInitialHp => Values.CursorHp;
    private int combo;
    private bool commented;
    protected override int Progress => combo;
    protected override Task AddRule() => Rule<ReplayComboPower>();
    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var point = new MoveState("POINT_MOVE", t => Play(t, "point", Values.Point, 1), One(Values.Point));
        var stream = new MoveState("STREAM_MOVE", t => Play(t, "stream", Values.Stream, Values.StreamHits),
            Many(Values.Stream, () => Values.StreamHits));
        var finale = new MoveState("FINALE_MOVE", Finish, Many(Values.Tap,()=>combo), Many(Values.Jump,()=>2),new BuffIntent());
        var echo = new MoveState("ECHO_MOVE", t => Play(t,"point",Values.Point,1),One(Values.Point));
        point.FollowUpState = stream;
        stream.FollowUpState = finale;
        finale.FollowUpState = point;
        return new MonsterMoveStateMachine([point,stream,finale,echo],point);
    }

    internal override IReadOnlyList<AbstractIntent> DisplayIntents(MoveState move) =>
        move.Id=="FINALE_MOVE" && combo==0 ? move.Intents.Skip(1).ToArray() : move.Intents;

    private async Task Play(IReadOnlyList<Creature> targets,string move,int damage,int hits)
    {
        try { await Attack(targets,move,damage,hits,i=>move+(i+1)); }
        finally { Stage?.Call("end_run"); }
        if (!Creature.IsAlive) return;
        combo=Values.Add(combo);
        Sync(Stage);
    }

    private async Task Finish(IReadOnlyList<Creature> targets)
    {
        int fire=combo;
        bool lost;
        try
        {
            lost=await Volley(targets,new Part(Values.Tap,fire,"finale#"),new Part(Values.Jump,2,"finale#"));
        }
        finally { Stage?.Call("end_run"); }
        if (!Creature.IsAlive) return;
        var result=Values.Resolve(fire,lost);
        combo=result.Fire;
        Follow(lost?"FINALE_MOVE":"POINT_MOVE");
        Sync(Stage);
        if (result.Strength!=0) await Strength(Creature,result.Strength);
        if (!lost && !commented && Creature.IsAlive)
        {
            commented=true;
            var pippi=CombatState.Players.FirstOrDefault(p=>p.Character is PippiCharacter && p.Creature.IsAlive);
            if (pippi!=null && pippi.Creature.GetCreatureNode()!=null)
                TalkCmd.Play(new LocString("monsters","PIPPI-GHOST_CURSOR.quip"),pippi.Creature,
                    pippi.Character.SpeechBubbleColor,VfxDuration.Standard);
        }
    }

    internal AttackIntent EchoForecast() => new ConditionalPoint(()=>Values.Point-combo,()=>Values.Point+Values.FinaleGain);
    private sealed class ConditionalPoint(Func<decimal> miss,Func<decimal> hit) : SingleAttackIntent(hit)
    {
        private LocString Label(string key,IEnumerable<Creature> targets,Creature owner)
        {
            var group=targets.ToArray();
            var label=new LocString("intents","PIPPI-CURSOR_ECHO."+key);
            label.Add("Miss",new SingleAttackIntent(miss).GetSingleDamage(group,owner));
            label.Add("Hit",GetSingleDamage(group,owner));
            return label;
        }
        public override LocString GetIntentLabel(IEnumerable<Creature> targets,Creature owner)=>Label("label",targets,owner);
        protected override LocString GetIntentDescription(IEnumerable<Creature> targets,Creature owner)=>Label("description",targets,owner);
    }
}
