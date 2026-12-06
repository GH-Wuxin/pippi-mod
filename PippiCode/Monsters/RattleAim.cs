using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Nodes.Cards.Holders;
using MegaCrit.Sts2.Core.Nodes.Combat;

namespace Pippi.PippiCode.Monsters;

// Previews live only on the local view and never call Tap.
internal static class RattleAim
{
    private static void Show(NHandCardHolder? holder)
    {
        var combat=CombatManager.Instance?.DebugOnlyGetState();
        if(combat==null)return;
        var card=holder?.CardModel;
        foreach(var c in combat.Enemies)
            if(c.IsAlive && c.Monster is RattleOni oni)
                oni.Aim(card!=null && card.CanPlay()?card.Type:null);
    }

    [HarmonyPatch(typeof(NHandCardHolder),"OnFocus")]
    private static class Focus { private static void Postfix(NHandCardHolder __instance)=>Show(__instance); }
    [HarmonyPatch(typeof(NHandCardHolder),"OnUnfocus")]
    private static class Blur { private static void Postfix()=>Show(null); }
    [HarmonyPatch(typeof(NCardPlay),nameof(NCardPlay._Ready))]
    private static class Start { private static void Postfix(NCardPlay __instance)=>Show(__instance.Holder); }
    [HarmonyPatch(typeof(NCardPlay),"Cleanup")]
    private static class Stop { private static void Prefix()=>Show(null); }
}
