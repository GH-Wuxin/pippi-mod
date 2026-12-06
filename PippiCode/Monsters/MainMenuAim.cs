using System.Runtime.CompilerServices;
using Godot;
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
    private static readonly ConditionalWeakTable<NCardPlay,Creature> Targets=new();
    private static readonly ConditionalWeakTable<Creature,NCardPlay> Owners=new();

    internal static bool IsAiming(Creature target) =>
        Owners.TryGetValue(target,out var owner) && GodotObject.IsInstanceValid(owner) && owner.IsInsideTree();

    internal static MoveState Display(Creature target,MoveState actual) =>
        target.Monster is MainMenuBoss boss && boss.CanSwitch && !FlashlightDisplay.MaskIntent(target)
            && IsAiming(target) ? boss.Shifted : actual;

    internal static void Forget(Creature target)
    {
        if(Owners.TryGetValue(target,out var play))Targets.Remove(play);
        Owners.Remove(target);
    }

    private static void Clear(NCardPlay play)
    {
        if(!Targets.TryGetValue(play,out var target))return;
        Forget(target);
        if(target.Monster is MainMenuBoss boss && target.IsAlive && target.CombatState!=null)
            _=boss.Refresh();
    }

    [HarmonyPatch(typeof(NCardPlay),"OnCreatureHover")]
    private static class Aim
    {
        private static void Postfix(NCardPlay __instance,NCreature __0)
        {
            var target=__0.Entity;
            if(Targets.TryGetValue(__instance,out var prior) && prior!=target)Clear(__instance);
            if(target.Monster is not MainMenuBoss boss || !boss.CanSwitch ||
                FlashlightDisplay.MaskIntent(target) || __instance.Holder?.CardModel is not { } card ||
                !MainMenuBoss.DirectAttack(card) || !card.CanPlayTargeting(target))return;
            if(IsAiming(target))return;
            Forget(target);
            Targets.Add(__instance,target);
            Owners.Add(target,__instance);
            _=boss.Refresh();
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
        private static void Prefix(NCardPlay __instance)=>Clear(__instance);
    }

    [HarmonyPatch(typeof(NCardPlay),nameof(NCardPlay._ExitTree))]
    private static class Removed
    {
        private static void Prefix(NCardPlay __instance)=>Clear(__instance);
    }
}
