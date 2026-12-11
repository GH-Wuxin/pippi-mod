using BaseLib.Abstracts;
using BaseLib.Patches.Content;
using Godot;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Encounters;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Acts;
using MegaCrit.Sts2.Core.Models.Dread;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.ValueProps;
using Pippi.PippiCode.Difficulty;
using Pippi.PippiCode.Powers;

namespace Pippi.PippiCode.Monsters;

// All decisions use combat state. The scene receives only a snapshot, including
// the information required to reconstruct a pose when a view is created late.
public abstract class LateActor : RhythmMonster
{
    public override string CustomVisualPath=>MainFile.ResPath+"/scenes/monsters/finale/"+Art+".tscn";
    protected static int T(int light,int normal)=>Rules.Tier(light,normal);
    protected static int H(int light,int normal)=>Rules.Hit(light,normal);
    protected static bool W=>Rules.White;
    protected static bool Dread=>RunManager.Instance.DebugOnlyGetState()?.GameMode==GameMode.Dread;
    protected int Phase=>!IsMutable || Creature.CombatState==null ? 0 :
        (Creature.CurrentHp*2<=Creature.MaxHp ? 1:0);
    protected virtual int[] Display=>[];
    internal virtual void OnPlan(string previous) { }
    protected abstract Task Rule();
    protected Task Apply<TPower>() where TPower:PowerModel => PowerCmd.Apply<TPower>(Context(),Creature,1,Creature,null);
    protected Task Give<TPower>(IReadOnlyList<Creature> targets,int amount) where TPower:PowerModel =>
        PowerCmd.Apply<TPower>(Context(),targets.Where(x=>x.IsAlive).ToArray(),amount,Creature,null);
    protected MoveState Hit(string id,string motion,int amount)=>new(id+"_MOVE",t=>Attack(t,motion,amount),One(amount));
    protected MoveState Series(string id,string motion,int amount,Func<int> count)=>
        new(id+"_MOVE",t=>Attack(t,motion,amount,count()),Many(amount,count));
    protected MoveState Rest(string id,string pose)=>new(id+"_MOVE",_=>Gesture(pose,[],()=>Task.CompletedTask),new StunIntent());
    protected static MonsterMoveStateMachine Cycle(MoveState[] moves,params MoveState[] extra)
    {
        for(int i=0;i<moves.Length;i++)moves[i].FollowUpState=moves[(i+1)%moves.Length];
        return new MonsterMoveStateMachine([..moves,..extra],moves[0]);
    }
    protected bool Showing(params string[] ids)=>IsMutable && !IsPerformingMove && ids.Any(s=>NextMove.Id==s+"_MOVE");
    protected void Switch(string id)
    {
        if(MoveStateMachine?.States.TryGetValue(id+"_MOVE",out var move)==true && move is MoveState to && NextMove!=to)
            SetMoveImmediate(to,true);
        Sync(Stage);
    }
    protected async Task Changed(string cue="")
    {
        if(!Creature.IsAlive)return;
        Sync(Stage);
        if(cue!="")Stage?.Call("cue",cue);
        await Refresh();
    }
    public override async Task AfterAddedToRoom()
    {
        await base.AfterAddedToRoom();
        await Rule();
        Sync(Stage);
    }
    internal override void Sync(Node2D? stage)
    {
        if(stage==null || !stage.IsInsideTree() || !IsMutable || Creature.CombatState==null)return;
        bool hidden=FlashlightDisplay.MaskIntent(Creature);
        stage.Call("status",hidden?"":NextMove.Id,Display,W,hidden);
    }
    public override Task AfterSideTurnStart(CombatSide side,IReadOnlyList<Creature> units,ICombatState combat)
    {
        Sync(Stage);return Task.CompletedTask;
    }
}
public abstract class LateRule : PippiPower
{
    protected abstract string RuleIcon {get;}
    public override PowerType Type=>PowerType.Buff;
    public override PowerStackType StackType=>PowerStackType.Single;
    public override string CustomPackedIconPath=>MainFile.ResPath+"/images/monsters/finale/icon_"+RuleIcon+".png";
    public override string CustomBigIconPath=>CustomPackedIconPath;
    protected override string SmartDescriptionLocKey=>IsMutable && Owner?.CombatState is {} c &&
        PippiChallengeModes.Whitecar(c.RunState) ? Id.Entry+".white" : base.SmartDescriptionLocKey;
}
public sealed class JackStreamPower : LateRule {protected override string RuleIcon=>"short";}
public sealed class HoldNotePower : LateRule {protected override string RuleIcon=>"long";}
public sealed class OffsetSwingPower : LateRule {protected override string RuleIcon=>"mage";}
public sealed class KeyChartPower : LateRule {protected override string RuleIcon=>"guard";}
public sealed class RallyBeatPower : LateRule {protected override string RuleIcon=>"ryuta";}
public sealed class FreezePosePower : LateRule {protected override string RuleIcon=>"agent";}
public sealed class GemJudgementPower : LateRule {protected override string RuleIcon=>"chirou";}
public sealed class DrumBalloonPower : LateRule {protected override string RuleIcon=>"taiko";}

public sealed class ShortNote : LateActor
{
    internal bool Medley {get;set;}
    protected override string Art=>"short";
    public override float DeathAnimLengthOverride => 1.36f;
    public override int MinInitialHp=>Medley?Rules.Hp(36,64):Rules.Hp(51,92);
    private int uses;
    private int Hits=>Math.Min(W?6:4,(W?3:2)+uses);
    protected override int[] Display=>[Hits];
    protected override Task Rule()=>Apply<JackStreamPower>();
    protected override MonsterMoveStateMachine GenerateMoveStateMachine()=>Loop(Hit("DROP","drop",H(9,12)),
        new MoveState("JACK_MOVE",async t=>{await Attack(t,"jack",H(5,6),Hits);uses++;},Many(H(5,6),()=>Hits)));
}

public sealed class LongNote : LateActor
{
    internal bool TailFirst {get;set;}
    protected override string Art=>"long";
    public override float DeathAnimLengthOverride => 2.21f;
    public override int MinInitialHp=>Rules.Hp(89,159);
    private bool holding,broken;
    private int Release=>broken?H(12,17):H(30,42);
    protected override int[] Display=>[holding?1:0,broken?1:0];
    protected override async Task Rule()
    {
        Creature.BlockChanged+=OnBlock;
        await Apply<HoldNotePower>();
    }
    private void OnBlock(int before,int now)
    {
        if(!holding || broken || now>0)return;
        broken=true;
        Stage?.Call("cue","crack");
        Sync(Stage);
        if(Creature.IsAlive && Creature.GetCreatureNode() is {} node) _=node.RefreshIntents();
    }
    public override bool ShouldClearBlock(Creature c)=>c!=Creature || !holding;
    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var hold=new MoveState("HOLD_MOVE",_=>Gesture("hold",[],async ()=>{
            await Block(Creature,T(23,32));
            if(W && Creature.IsAlive)await Block(Creature,T(23,32));
            broken=false;holding=true;OnBlock(0,Creature.Block);Sync(Stage);
        }),new DefendIntent());
        var release=new MoveState("LIFT_MOVE",async t=>{
            int damage=Release;
            holding=false;
            if(Creature.Block>0)await CreatureCmd.LoseBlock(Context(),Creature,Creature.Block,null);
            await Attack(t,broken?"loose":"lift",damage);
            broken=false;
        },new SingleAttackIntent(()=>Release));
        var tail=Hit("TAIL","tail",H(12,17));
        return TailFirst?Loop(tail,hold,release):Loop(hold,release,tail);
    }
}

public sealed class OffsetMage : LateActor
{
    protected override string Art=>"mage";
    public override float DeathAnimLengthOverride => 4.86f;
    public override int MinInitialHp=>Rules.Hp(197,368);
    protected override Task Rule()=>Apply<OffsetSwingPower>();
    private MoveState Tune(string id)=>new(id+"_MOVE",t=>Gesture("tune",[],async ()=>{
        await Strength(Creature,T(6,8));await Give<FrailPower>(t,W?2:1);
        if(W)await Give<VulnerablePower>(t,1);
    }),new BuffIntent(),new DebuffIntent());
    protected override MonsterMoveStateMachine GenerateMoveStateMachine()=>Cycle([
        Hit("EARLY","early",H(15,22)),Tune("LATER"),Hit("LATE","late",H(34,52)),
        Hit("LATE_AGAIN","late",H(34,52)),Tune("EARLIER"),Hit("EARLY_AGAIN","early",H(15,22))],
        Hit("TICK","early",H(15,22)));
}

public abstract class LaneGuard : LateActor
{
    protected abstract int Lane {get;}
    protected override string Art=>"guard"+"dfjk"[Lane];
    public override float DeathAnimLengthOverride => 2.54f;
    public override int MinInitialHp=>Rules.Hp(75,148);
    protected override Task Rule()=>Apply<KeyChartPower>();
    private static readonly string[] Chart=["1001","0211","3400","0123","1041","5555"];
    private int Note(int row)=>W && row==4 && Lane is 0 or 3 ? 3 : Chart[row][Lane]-'0';
    private int Row=>Math.Max(0,CombatState.RoundNumber-1)%6;
    private bool solo;
    private int Gain=>T(3,4);
    internal override int GainBeforeBonus(string id)=>id=="SOLO_LIFT_MOVE"?Gain:0;
    protected override int[] Display=>NextMove.Id switch {
        "SOLO_TAP_MOVE"=>[Lane,1,3], "SOLO_JACK_MOVE"=>[Lane,3,4], "SOLO_LIFT_MOVE"=>[Lane,4,1],
        _=>[Lane,Note(Row),Alone?(Note(Row)==2?4:1):Note((Row+1)%6)]
    };
    private bool Alone=>!CombatState.Enemies.Any(c=>c.IsAlive && c!=Creature && c.Monster is LaneGuard);
    public override Task AfterDeath(PlayerChoiceContext context,Creature dead,CardModel? source,bool prevented,float duration)
    {
        if(!prevented && dead.Monster is LaneGuard && Creature.IsAlive && Creature.CombatState!=null)Sync(Stage);
        return Task.CompletedTask;
    }
    internal override void OnPlan(string previous)
    {
        if(solo || previous=="UNSET_MOVE" || CombatState.RoundNumber<2)return;
        if(Alone)
        {
            solo=true;
            bool held=previous.StartsWith("ROW_") && Move(previous).Intents.Any(i=>i is DefendIntent);
            Switch(held?"SOLO_LIFT":"SOLO_TAP");
        }
        else if(NextMove.Id!="STUNNED")Switch("ROW_"+(Row+1));
    }
    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        MoveState Build(int i)
        {
            string k="ROW_"+(i+1);
            return Note(i) switch {
                0=>new MoveState(k+"_MOVE",_=>Task.CompletedTask,new StunIntent()),
                1=>Hit(k,"key",H(14,20)),
                2=>new MoveState(k+"_MOVE",_=>Gesture("hold",[],()=>Block(Creature,T(15,21))),new DefendIntent()),
                3=>Series(k,"jack",H(8,11),()=>W?3:2),
                4=>Hit(k,"lift",H(26,38)),
                _=>new MoveState(k+"_MOVE",_=>Gesture("faster",[],()=>Strength(Creature,Gain)),new BuffIntent())
            };
        }
        var tap=Hit("SOLO_TAP","key",H(14,20));
        var jack=Series("SOLO_JACK","jack",H(8,11),()=>W?3:2);
        var lift=new MoveState("SOLO_LIFT_MOVE",async t=>{
            await Attack(t,"lift",H(26,38));
            if(Creature.IsAlive)await Strength(Creature,Gain);
        },One(H(26,38)),new BuffIntent());
        tap.FollowUpState=jack;jack.FollowUpState=lift;lift.FollowUpState=tap;
        return Cycle(Enumerable.Range(0,6).Select(Build).ToArray(),tap,jack,lift,Hit("TICK","key",H(14,20)));
    }
}
public sealed class GuardD : LaneGuard {protected override int Lane=>0;}
public sealed class GuardF : LaneGuard {protected override int Lane=>1;}
public sealed class GuardJ : LaneGuard {protected override int Lane=>2;}
public sealed class GuardK : LaneGuard {protected override int Lane=>3;}
