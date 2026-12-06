using System.Reflection.Emit;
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

// Orb tooltips normally pass the pool title to the inline energy formatter.
// For Pippi, BaseLib needs the pool's energy key to resolve TextEnergyIconPath.
[HarmonyPatch(typeof(OrbModel), nameof(OrbModel.HoverTips), MethodType.Getter)]
internal static class PippiOrbEnergyHoverTip
{
    private static string EnergyPrefix(CardPoolModel pool) =>
        pool is PippiCardPool ? pool.EnergyColorName : pool.Title;

    private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
    {
        var code = instructions.ToList();
        var title = AccessTools.PropertyGetter(typeof(CardPoolModel), nameof(CardPoolModel.Title));
        var reads = code.Where(op => op.Calls(title)).ToArray();
        if (reads.Length != 1 || !code.Any(op => op.LoadsConstant("energyPrefix")))
        {
            MainFile.Logger.Warn("Orb tooltip energy prefix lookup changed. Leaving the native getter intact.");
            return code;
        }

        reads[0].opcode = OpCodes.Call;
        reads[0].operand = AccessTools.Method(typeof(PippiOrbEnergyHoverTip), nameof(EnergyPrefix));
        return code;
    }
}
