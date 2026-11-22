using HarmonyLib;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Relics;
using MegaCrit.Sts2.Core.Runs;
using PippiCharacter = Pippi.PippiCode.Character.Pippi;

namespace Pippi.PippiCode.Relics;

internal static class PippiYummyCookieArt
{
    private const string IconName = "yummy_cookie_pippi";

    internal static bool UsesPippiArt(RelicModel relic)
    {
        if (relic is not YummyCookie)
            return false;
        if (relic.IsMutable && relic.Owner is { } owner)
            return owner.Character is PippiCharacter;

        var run = RunManager.Instance.DebugOnlyGetState();
        return run?.Players.FirstOrDefault(player => player.NetId == LocalContext.NetId)?.Character
            is PippiCharacter;
    }

    [HarmonyPatch(typeof(RelicModel), nameof(RelicModel.PackedIconPath), MethodType.Getter)]
    private static class SmallIcon
    {
        private static void Postfix(RelicModel __instance, ref string __result)
        {
            if (UsesPippiArt(__instance))
                __result = $"{MainFile.ResPath}/images/relics/{IconName}.png";
        }
    }

    [HarmonyPatch(typeof(RelicModel), "PackedIconOutlinePath", MethodType.Getter)]
    private static class Outline
    {
        private static void Postfix(RelicModel __instance, ref string __result)
        {
            if (UsesPippiArt(__instance))
                __result = $"{MainFile.ResPath}/images/relics/{IconName}_outline.png";
        }
    }

    [HarmonyPatch(typeof(RelicModel), "BigIconPath", MethodType.Getter)]
    private static class LargeIcon
    {
        private static void Postfix(RelicModel __instance, ref string __result)
        {
            if (UsesPippiArt(__instance))
                __result = $"{MainFile.ResPath}/images/relics/big/{IconName}.png";
        }
    }
}
