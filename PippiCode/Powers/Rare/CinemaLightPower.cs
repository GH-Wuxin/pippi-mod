using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.Models;

namespace Pippi.PippiCode.Powers;

public sealed class CinemaLightPower : RareBuff
{
    internal const int Limit = 30;
    public override PowerStackType StackType => PowerStackType.Counter;

    public override Task AfterPlayerTurnStartEarly(MegaCrit.Sts2.Core.GameActions.Multiplayer.PlayerChoiceContext context,
        MegaCrit.Sts2.Core.Entities.Players.Player player) => player == Owner.Player
        ? MegaCrit.Sts2.Core.Commands.PowerCmd.Remove(this) : Task.CompletedTask;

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
