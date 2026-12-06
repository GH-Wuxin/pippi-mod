using HarmonyLib;
using MegaCrit.Sts2.Core.Commands.Builders;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using System.Reflection;
using Godot;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Cards;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.MonsterMoves;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using MegaCrit.Sts2.Core.ValueProps;
using Pippi.PippiCode.Difficulty;
using Pippi.PippiCode.Powers;

namespace Pippi.PippiCode.Monsters;

public sealed class OldMapGhost : HiveActor
{
    protected override string Art=>"ghost";
    public override int MinInitialHp=>R.Hp(57,98);
    internal bool Right {get;set;}
    internal bool Pending {get;set;}
    internal bool Spent {get;set;}
    internal Vector2 Seat {get;set;}
    internal override bool Alternate=>Right;
    internal override bool Updated=>Pending;
    internal override bool Paired=>!Spent;
    internal override Creature? LinkTarget=>!Right&&!Spent&&IsMutable
        ?CombatState.Enemies.FirstOrDefault(c=>c.IsAlive&&c.Monster is OldMapGhost { Right:true }):null;
    protected override Task AddRule()=>Pending?Rule<PendingMapPower>():Rule<GraveUpdatePower>();

    public override Task BeforeCombatStart()
    {
        Seat=Creature.GetCreatureNode()?.Position??Vector2.Zero;
        return base.BeforeCombatStart();
    }

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var rise=new MoveState("RISE_MOVE",t=>Attack(t,"rise",R.Hit(10,14)),One(R.Hit(10,14)));
        var fade=Pending?new MoveState("FADE_MOVE",Fade,new BuffIntent(),new StatusIntent(1)):
            new MoveState("FADE_MOVE",Fade,new BuffIntent());
        var dig=new MoveState("DIG_MOVE",t=>Attack(t,"dig",R.Hit(15,20)),One(R.Hit(15,20)));
        rise.FollowUpState=fade;fade.FollowUpState=dig;dig.FollowUpState=rise;
        // A player-side return gets a visible rest. During an enemy turn the
        // new actor is outside the turn snapshot and can start on Rise.
        if(Pending&&CombatState.CurrentSide==CombatSide.Player)
        {
            var rest=new MoveState("RETURN_MOVE",_=>Task.CompletedTask,new StunIntent());
            rest.FollowUpState=rise;
            return new MonsterMoveStateMachine([rest,rise,fade,dig],rest);
        }
        return new MonsterMoveStateMachine([rise,fade,dig],Right&&!Pending?fade:rise);
    }

    private Task Fade(IReadOnlyList<Creature> t)=>Gesture("fade",t,async ()=>{
        await Strength(Creature,R.GhostGain);
        if(Pending)
            await CardPileCmd.AddToCombatAndPreview<Dazed>(t.Where(c=>c.IsAlive),PileType.Discard,1,null);
    });

    protected override Task OnLoss(Creature dead)
    {
        if(!Spent && dead.Monster is OldMapGhost other)
            GraveResolution.Remember(this,other,dead.MaxHp);
        return Task.CompletedTask;
    }

    internal async Task Restore(OldMapGhost lost,int maximum)
    {
        if(Spent||!Creature.IsAlive||Creature.CombatState is not CombatState state||
            !state.Enemies.Contains(Creature)||!state.PlayerCreatures.Any(c=>c.IsAlive))return;
        Spent=true;
        await RemoveRule<GraveUpdatePower>();
        Sync(Stage);
        if(!Creature.IsAlive)return;
        var restored=(OldMapGhost)ModelDb.Monster<OldMapGhost>().ToMutable();
        restored.Pending=restored.Spent=true;restored.Right=lost.Right;restored.Seat=lost.Seat;
        // The original maximum already includes party size, ascension and HR.
        var body=state.CreateCreature(restored,CombatSide.Enemy,null);
        body.SetMaxHpInternal(maximum);
        body.SetCurrentHpInternal(R.ReturnHealth(maximum));
        await CreatureCmd.Add(body);
        if(!restored.Right)state.SetEnemyIndex(body,0);
        if(body.GetCreatureNode() is {} node)
        {
            node.Position=lost.Seat;
            NCombatRoom.Instance?.UpdateCreatureNavigation();
        }
        restored.Sync(restored.Stage);
        restored.Stage?.Call("republish");
        if(R.White&&body.IsAlive)await Strength(body,R.ReturnStrength);
        await restored.Refresh();
    }
}

// Wait for the outer card, potion or damage effect, including its nested hits
// and reactions. A second casualty in that same effect leaves nobody to update.
// Each asynchronous action owns its own scope even during multiplayer choices.
internal static class GraveResolution
{
    internal sealed class Batch
    {
        internal OldMapGhost? Survivor,Lost;
        internal int Maximum;
        internal Task Finish()=>Survivor!=null&&Lost!=null?Survivor.Restore(Lost,Maximum):Task.CompletedTask;
    }
    private static readonly AsyncLocal<Batch?> Active=new();
    internal static void Remember(OldMapGhost survivor,OldMapGhost lost,int maximum)
    {
        if(Active.Value is not {} batch)return;
        batch.Survivor=survivor;batch.Lost=lost;batch.Maximum=maximum;
    }
    private static Batch? Begin()
    {
        if(Active.Value!=null||CombatManager.Instance.DebugOnlyGetState()?.Encounter is not GraveyardPair)return null;
        return Active.Value=new Batch();
    }
    private static async Task Complete(Task original,Batch batch){await original;await batch.Finish();}
    private static async Task<T> Complete<T>(Task<T> original,Batch batch)
    {
        var result=await original;await batch.Finish();return result;
    }
    [HarmonyPatch]
    private static class Effect
    {
        private static IEnumerable<MethodBase> TargetMethods()
        {
            yield return AccessTools.Method(typeof(CardModel),nameof(CardModel.OnPlayWrapper));
            yield return AccessTools.Method(typeof(PotionModel),nameof(PotionModel.OnUseWrapper));
            yield return AccessTools.Method(typeof(MonsterModel),nameof(MonsterModel.PerformMove));
            yield return AccessTools.Method(typeof(CreatureCmd),nameof(CreatureCmd.Kill),[typeof(IReadOnlyCollection<Creature>),typeof(CardModel),typeof(bool)]);
        }
        private static void Prefix(out Batch? __state)=>__state=Begin();
        private static void Postfix(Batch? __state,ref Task __result)
        {
            if(__state==null)return;
            Active.Value=null;__result=Complete(__result,__state);
        }
    }
    [HarmonyPatch(typeof(AttackCommand),nameof(AttackCommand.Execute))]
    private static class Attack
    {
        private static void Prefix(out Batch? __state)=>__state=Begin();
        private static void Postfix(Batch? __state,ref Task<AttackCommand> __result)
        {
            if(__state==null)return;
            Active.Value=null;__result=Complete(__result,__state);
        }
    }
    [HarmonyPatch]
    private static class Damage
    {
        private static MethodBase TargetMethod()=>AccessTools.GetDeclaredMethods(typeof(CreatureCmd))
            .Single(m=>m.Name==nameof(CreatureCmd.Damage)&&m.GetParameters().Length==8&&m.GetParameters()[1].ParameterType==typeof(IEnumerable<DamageTargetData>));
        private static void Prefix(out Batch? __state)=>__state=Begin();
        private static void Postfix(Batch? __state,ref Task<IEnumerable<DamageResult>> __result)
        {
            if(__state==null)return;
            Active.Value=null;__result=Complete(__result,__state);
        }
    }
}
