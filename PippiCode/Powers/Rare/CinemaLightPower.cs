using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.Models;

namespace Pippi.PippiCode.Powers;

public sealed class CinemaLightPower : RareBuff
{
    public override PowerStackType StackType => PowerStackType.Single;
    public override string CustomPackedIconPath => MainFile.ResPath + "/images/ui/one_note.tres";
    public override string CustomBigIconPath => CustomPackedIconPath;

    [HarmonyPatch(typeof(Hook), nameof(Hook.ShouldClearBlock))]
    private static class RetainBlock
    {
        // Give native Barricade, Blur and other full retention their ordinary priority.
        private static void Postfix(Creature __1, ref AbstractModel __2, ref bool __result)
        {
            if (!__result || __1.Block <= 0 || __1.GetPower<CinemaLightPower>() is not { } power) return;
            __1.LoseBlockInternal(Math.Max(0, __1.Block - power.Amount));
            __2 = power;
            __result = false;
        }
    }
}
