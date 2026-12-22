using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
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
public sealed class HoldNotePower : LateRule
{
    protected override string RuleIcon=>"long";
    protected override IEnumerable<DynamicVar> CanonicalVars=>[new DynamicVar("Damage",0)];
    protected override string SmartDescriptionLocKey {
        get {
            if(IsMutable && Owner?.Monster is LongNote note && Owner.CombatState is {} combat)
                DynamicVars["Damage"].BaseValue=new SingleAttackIntent(note.Reduced).GetSingleDamage(combat.PlayerCreatures,Owner);
            return Id.Entry+".smartDescription";
        }
    }
}
public sealed class KeyChartPower : LateRule
{
    protected override string RuleIcon=>"guard";
    protected override string SmartDescriptionLocKey=>Id.Entry+".smartDescription";
}
public sealed class RallyBeatPower : LateRule
{
    protected override string RuleIcon=>"ryuta";
    protected override IEnumerable<DynamicVar> CanonicalVars=>[new DynamicVar("Threshold",0)];
    protected override string SmartDescriptionLocKey {
        get {
            if(IsMutable && Owner!=null)DynamicVars["Threshold"].BaseValue=Owner.MaxHp/2;
            return Id.Entry+".smartDescription";
        }
    }
}
public sealed class FreezePosePower : LateRule
{
    protected override IEnumerable<MegaCrit.Sts2.Core.HoverTips.IHoverTip> ExtraHoverTips=>[ManualPlayTip.Create()];
    protected override string RuleIcon=>"agent";
    private int Left=>IsMutable && Owner?.CombatState!=null && Owner.Monster is AgentJay agent ? agent.Remaining : 3;
    public override LocString Title=>Left==0?new("powers",Id.Entry+".perfectTitle"):base.Title;
    protected override IEnumerable<DynamicVar> CanonicalVars=>[new DynamicVar("Left",3)];
    protected override string SmartDescriptionLocKey {
        get {
            if(IsMutable)DynamicVars["Left"].BaseValue=Left;
            return Id.Entry+(Left==0?".perfect":".smartDescription");
        }
    }
}
public sealed class GemJudgementPower : LateRule
{
    protected override IEnumerable<MegaCrit.Sts2.Core.HoverTips.IHoverTip> ExtraHoverTips=>[ManualPlayTip.Create()];
    protected override string RuleIcon=>"chirou";
    private Chirou? Boss=>IsMutable && Owner?.CombatState!=null?Owner.Monster as Chirou:null;
    protected override bool IsVisibleInternal=>!IsMutable || Boss?.LocalNext!=null;
    public override LocString Title=>Boss?.Missed==true?new("powers",Id.Entry+".missTitle"):base.Title;
    internal void Refresh()=>InvokeDisplayAmountChanged();
    protected override string SmartDescriptionLocKey=>Id.Entry+(Boss?.LocalNext switch {
        CardType.Attack=>".attack",CardType.Skill=>".skill",_=>".smartDescription"});
    // The same native query is used by the hand and by SpendResources. Never stamp a price on the card.
    public override bool TryModifyEnergyCostInCombatLate(CardModel card,decimal originalCost,out decimal modifiedCost)
    {
        modifiedCost=originalCost;
        if(originalCost<=0 || !card.IsMutable || card.EnergyCost.CostsX || Boss is not {} boss ||
           boss.Creature.IsDead || boss.NextMove?.Id!="FACET_MOVE" || card.Owner.Creature.CombatState!=Owner.CombatState ||
           card.Type!=boss.NextFor(card.Owner.NetId))return false;
        modifiedCost=Math.Max(0,originalCost-1);
        return true;
    }
    public override Task AfterRemoved(Creature oldOwner){
        if(oldOwner.CombatState is {} combat)
            foreach(var p in combat.Players)
                if(p.PlayerCombatState?.Hand is {} h)foreach(var card in h.Cards.ToArray())card.InvokeEnergyCostChanged();
        return Task.CompletedTask;
    }
}
public sealed class TaikoRollPower : LateRule
{
    protected override string RuleIcon=>"taiko";
    private Taikonator? Boss=>IsMutable?Owner?.Monster as Taikonator:null;
    protected override bool IsVisibleInternal=>!IsMutable || Boss?.Rolling==true;
    public override int DisplayAmount=>Boss?.Remaining??0;
    internal void Refresh()=>InvokeDisplayAmountChanged();
    protected override IEnumerable<IHoverTip> ExtraHoverTips=>[ManualPlayTip.Create()];
}
public sealed class DrumBalloonPower : LateRule
{
    protected override string RuleIcon=>"taiko";
    protected override IEnumerable<DynamicVar> CanonicalVars=>[new DynamicVar("Left",0)];
    protected override string SmartDescriptionLocKey {
        get {
            if(IsMutable && Owner?.Monster is Taikonator taiko)DynamicVars["Left"].BaseValue=taiko.Durability;
            return Id.Entry+".smartDescription";
        }
    }
}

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
    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var drop=Hit("DROP","drop",Medley?H(4,6):H(9,12));
        var jack=new MoveState("JACK_MOVE",async t=>{await Attack(t,"jack",H(5,6),Hits);uses++;},Many(H(5,6),()=>Hits));
        if(Medley)return Loop(drop,Rest("REST","hold"),Hit("LIGHT","drop",H(4,6)),jack);
        if(Swarm)return Loop(jack,drop,Hit("LIGHT","drop",H(6,9)));
        return Loop(drop,jack);
    }
    internal bool Swarm {get;set;}
}

public sealed class LongNote : LateActor
{
    internal bool TailFirst {get;set;}
    protected override string Art=>"long";
    public override float DeathAnimLengthOverride => 2.21f;
    public override int MinInitialHp=>Rules.Hp(89,159);
    private bool holding,broken;
    internal int Reduced=>H(12,17);
    private int Release=>broken?Reduced:H(30,42);
    protected override int[] Display=>[holding?1:0,broken?1:0];
    protected override Task Rule()
    {
        Creature.BlockChanged+=OnBlock;
        return Task.CompletedTask;
    }
    private void OnBlock(int before,int now)
    {
        if(!holding || broken || now>0)return;
        broken=true;
        if(Creature.GetPower<HoldNotePower>() is {} p)_=PowerCmd.Remove(p);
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
            broken=false;holding=true;
            if(Creature.Block>0)await Apply<HoldNotePower>();
            OnBlock(0,Creature.Block);Sync(Stage);
        }),new DefendIntent());
        var release=new MoveState("LIFT_MOVE",async t=>{
            int damage=Release;
            holding=false;
            if(Creature.GetPower<HoldNotePower>() is {} p)await PowerCmd.Remove(p);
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
    protected override Task Rule()=>Task.CompletedTask;
    protected override MonsterMoveStateMachine GenerateMoveStateMachine()=>Cycle([
        Hit("EARLY","early",H(14,20)),Rest("LATER","tune"),Hit("LATE","late",H(30,42)),
        new MoveState("EARLIER_MOVE",_=>Gesture("tune",[],()=>Block(Creature,T(8,12))),new DefendIntent())],
        Hit("TICK","early",H(14,20)));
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
    private int Gain=>T(3,4);
    internal int Total()
    {
        if(Creature.CombatState is not {} battle||FlashlightDisplay.MaskIntent(Creature))return 0;
        return battle.Enemies.Where(c=>c.IsAlive && c.Monster is LaneGuard {NextMove:not null} && !MainMenuAim.PreviewKill(c))
            .Sum(c=>PippiTempoCombat.ForecastFor(c.Monster!.NextMove,c).OfType<AttackIntent>()
                .Sum(a=>a.GetTotalDamage(battle.PlayerCreatures,c)));
    }
    protected override int[] Display
    {
        get {
            bool first=CombatState.Enemies.FirstOrDefault(c=>c.IsAlive && c.Monster is LaneGuard)==Creature;
            return [Lane,MainMenuAim.PreviewKill(Creature)?0:Note(Row),Note((Row+1)%6),first?Total():-1];
        }
    }
    public override Task AfterDeath(PlayerChoiceContext context,Creature dead,CardModel? source,bool prevented,float duration)
    {
        if(!prevented && dead.Monster is LaneGuard && Creature.IsAlive && Creature.CombatState!=null)Sync(Stage);
        return Task.CompletedTask;
    }
    internal override void OnPlan(string previous)
    {
        if(previous!="UNSET_MOVE" && CombatState.RoundNumber>=2 && NextMove.Id!="STUNNED")Switch("ROW_"+(Row+1));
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
        return Cycle(Enumerable.Range(0,6).Select(Build).ToArray(),Hit("TICK","key",H(14,20)));
    }
}
public sealed class GuardD : LaneGuard {protected override int Lane=>0;}
public sealed class GuardF : LaneGuard {protected override int Lane=>1;}
public sealed class GuardJ : LaneGuard {protected override int Lane=>2;}
public sealed class GuardK : LaneGuard {protected override int Lane=>3;}
