using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Models;

namespace Pippi.PippiCode.Monsters;

internal static class EncounterPlans
{
    // Lock damage and phase when the engine announces a new move.
    [HarmonyPatch(typeof(MonsterModel),nameof(MonsterModel.RollMove))]
    private static class Announce
    {
        private static void Prefix(MonsterModel __instance,out string __state)=>__state=__instance.NextMove.Id;
        private static void Postfix(MonsterModel __instance,string __state)
        {
            if(__instance is LateActor late)late.OnPlan(__state);
        }
    }

    // A forced switch (menu selection, solo lane or bow) is not written to
    // the vanilla roll log. Resume the actual telegraph after a normal stun.
    [HarmonyPatch(typeof(Creature),nameof(Creature.StunInternal))]
    private static class Resume
    {
        private static void Prefix(Creature __instance,ref string? nextMoveId)
        {
            var m=__instance.Monster;
            if(m is not (MainMenuBoss or LaneGuard or Ippongi or Chirou or Taikonator or AgentJay or GhostCursor or RattleOni or HungryPlatter)
                || !string.IsNullOrEmpty(nextMoveId))return;
            if(m.MoveStateMachine?.States.ContainsKey(m.NextMove.Id)==true)nextMoveId=m.NextMove.Id;
        }
    }
}
