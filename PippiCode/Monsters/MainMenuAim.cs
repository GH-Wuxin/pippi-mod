using System.Runtime.CompilerServices;
using Godot;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using Pippi.PippiCode.Character;
using Pippi.PippiCode.Cards;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using MegaCrit.Sts2.Core.Nodes.Combat;
using Pippi.PippiCode.Difficulty;

namespace Pippi.PippiCode.Monsters;

// A local hover is reversible and never enters the networked move machine.
// Mouse and controller selection both call the same NCardPlay methods.
internal static class MainMenuAim
{
    private static readonly ConditionalWeakTable<Creature,NCardPlay> Held=new();
    private static readonly ConditionalWeakTable<NCardPlay,AgentJay> Poses=new();
    internal static bool PickingUp(Creature c)=>Held.TryGetValue(c,out var play) &&
        GodotObject.IsInstanceValid(play) && play.IsInsideTree();

    [HarmonyPatch(typeof(NCardPlay),nameof(NCardPlay._Ready))]
    private static class PosePreview
    {
        private static void Postfix(NCardPlay __instance)
        {
            Callable.From(()=>{
                if(!GodotObject.IsInstanceValid(__instance) || !__instance.IsInsideTree() ||
                   __instance.Holder?.CardModel?.CombatState is not {} state)return;
                foreach(var c in state.Enemies)
                {
                    if(c is not {IsAlive:true, Monster:AgentJay {Remaining:0} agent} ||
                        agent.NextMove.Id!="POSE_MOVE" || FlashlightDisplay.MaskIntent(c))continue;
                    Held.AddOrUpdate(c,__instance);
                    Poses.AddOrUpdate(__instance,agent);
                    _=agent.Refresh();
                    break;
                }
            }).CallDeferred();
        }
    }
    private static void Drop(NCardPlay play)
    {
        if(Poses.TryGetValue(play,out var agent)){
            Poses.Remove(play);
            if(Held.TryGetValue(agent.Creature,out var held) && held==play){
                Held.Remove(agent.Creature);
                _=agent.Refresh();
            }
        }
        Clear(play);
    }
    private static readonly ConditionalWeakTable<NCardPlay,Creature> Targets=new();
    private static readonly ConditionalWeakTable<Creature,NCardPlay> Owners=new();

    internal static bool IsAiming(Creature target) =>
        Owners.TryGetValue(target,out var owner) && GodotObject.IsInstanceValid(owner) && owner.IsInsideTree();

    internal static MoveState Display(Creature target,MoveState actual) =>
        target.Monster is MainMenuBoss boss && boss.CanSwitch && !FlashlightDisplay.MaskIntent(target)
            && IsAiming(target) ? boss.Shifted : actual;

    private sealed record Projection(int Damage, int Hits);
    private static readonly ConditionalWeakTable<NCardPlay,Projection> Projected=new();
    private static Projection? For(Creature creature) =>
        IsAiming(creature) && Owners.TryGetValue(creature,out var play) &&
        Projected.TryGetValue(play,out var p) ? p : null;
    internal static bool PreviewKill(Creature target)=>
        For(target) is {} p && p.Damage>=target.CurrentHp+target.Block;

    internal static IReadOnlyList<AbstractIntent> Preview(Creature c, MoveState move, IReadOnlyList<AbstractIntent> actual)
    {
        if(For(c) is not {} p)return actual;
        if(PreviewKill(c))return [new StunIntent()];
        if(c.Monster is Ippongi && c.HasPower<RallyBeatPower>() &&
            c.CurrentHp-Math.Max(0,p.Damage-c.Block)<=c.MaxHp/2)return [new StunIntent()];
        if(actual.Count==0 || actual[0] is not AttackIntent {DamageCalc:{} damage} attack)return actual;
        return (c.Monster,move.Id) switch
        {
            (StackedBug,"JUMP_MOVE")=>[TempoForecast.Counted(damage,()=>Math.Max(1,attack.Repeats-p.Hits))],
            (LongNote note,"LIFT_MOVE") when c.Block>0 && p.Damage>=c.Block=>[new SingleAttackIntent(note.Reduced)],
            (Taikonator robot,"CRUSH_MOVE") when robot.Durability>0 && p.Damage>=robot.Durability=>[new SingleAttackIntent(damage)],
            _=>actual
        };
    }
    private static void Refresh(Creature target)
    {
        if(target.CombatState is not {} battle || target.Monster is not RhythmMonster monster)return;
        if(monster is LaneGuard)
            foreach(var enemy in battle.Enemies)
                if(enemy is {IsAlive:true, Monster: LaneGuard g})g.Sync(g.Stage);
        if(monster is MainMenuBoss menu)menu.Sync(menu.Stage);
        _=monster.Refresh();
    }
    internal static void Forget(Creature target)
    {
        if(Owners.TryGetValue(target,out var play)){Targets.Remove(play);Projected.Remove(play);}
        Owners.Remove(target);
    }

    private static void Clear(NCardPlay play)
    {
        if(!Targets.TryGetValue(play,out var target))return;
        Forget(target);
        Refresh(target);
    }

    [HarmonyPatch(typeof(NCardPlay),"OnCreatureHover")]
    private static class Aim
    {
        private static void Postfix(NCardPlay __instance,NCreature __0)
        {
            var target=__0.Entity;
            if(Targets.TryGetValue(__instance,out var prior) && prior!=target)Clear(__instance);
            if(target.Monster is not (MainMenuBoss {CanSwitch:true} or LongNote or Taikonator or Ippongi or LaneGuard or StackedBug) ||
                FlashlightDisplay.MaskIntent(target) || __instance.Holder?.CardModel is not { } card ||
                !MainMenuBoss.DirectAttack(card) || !card.CanPlayTargeting(target))return;
            if(IsAiming(target))return;
            Forget(target);
            if(target.Monster is not MainMenuBoss)
            {
                // Clone the actual variable, including the card's contextual calculation.
                // Aiming must never edit the card or spend pending Combo/Chimera hits.
                var value=card is PenPry ? card.DynamicVars["PryDamage"].Clone() :
                    card.DynamicVars.Values.OfType<DamageVar>().FirstOrDefault()?.Clone();
                if(value==null)return;
                value.UpdateCardPreview(card,CardPreviewMode.Normal,target,true);
                int hits=card is PippiCard p ? ChartRules.For(card.Owner).PreviewPrimaryHits(p) :
                    card.DynamicVars.Values.FirstOrDefault(v=>v.Name=="Hits")?.IntValue??1;
                int strip=card is PenPry?(int)HiddenCombat.StripBudget(target,card.DynamicVars["Percent"].IntValue):0;
                Projected.Add(__instance,new Projection(strip+Math.Max(0,(int)value.PreviewValue)*hits,hits));
            }
            Targets.Add(__instance,target);
            Owners.Add(target,__instance);
            Refresh(target);
        }
    }

    [HarmonyPatch(typeof(NCardPlay),"ClearTarget")]
    private static class Unhover
    {
        private static void Postfix(NCardPlay __instance)=>Clear(__instance);
    }

    [HarmonyPatch(typeof(NCardPlay),"Cleanup")]
    private static class Finished
    {
        private static void Prefix(NCardPlay __instance)=>Drop(__instance);
    }

    [HarmonyPatch(typeof(NCardPlay),nameof(NCardPlay._ExitTree))]
    private static class Removed
    {
        private static void Prefix(NCardPlay __instance)=>Drop(__instance);
    }
}
