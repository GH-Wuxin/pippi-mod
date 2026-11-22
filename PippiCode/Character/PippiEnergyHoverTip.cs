using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Combat;

namespace Pippi.PippiCode.Character;

[HarmonyPatch(typeof(NEnergyCounter), nameof(NEnergyCounter._Ready))]
internal static class PippiEnergyHoverTip
{
    private static void Postfix(Player ____player, ref HoverTip ____hoverTip)
    {
        if (____player.Character is not Pippi)
            return;

        var description = new LocString("static_hover_tips", "ENERGY_COUNT.description");
        description.Add("energyPrefix", ModelDb.CardPool<PippiCardPool>().EnergyColorName);
        var title = new LocString("static_hover_tips", "ENERGY_COUNT.title");
        ____hoverTip = new HoverTip(title, description, null);
    }
}
