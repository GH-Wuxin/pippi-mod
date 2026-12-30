using HarmonyLib;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.Models;

namespace Pippi.PippiCode.Powers;

public sealed class ScoreV2Power : RareBuff
{
    // The game notifies only the selected source. Keep the other turns for later.
    public override Task AfterTakingExtraTurn(Player player)
    {
        if (player != Owner.Player) return Task.CompletedTask;
        Flash();
        return PowerCmd.Decrement(this);
    }
}

// Give native and relic turns (including Bancho DT) priority. A skipped original
// means another rule, such as ppy's forced phase action, took over the decision.
[HarmonyPatch(typeof(Hook), nameof(Hook.ShouldTakeExtraTurn))]
internal static class ScoreV2ExtraTurn
{
    private static void Postfix(Player player, bool __runOriginal, ref AbstractModel? source, ref bool __result)
    {
        if (!__runOriginal || __result || player.Creature.IsDead ||
            player.Creature.ActivePower<ScoreV2Power>() is not { Amount: > 0 } pending) return;
        source = pending;
        __result = true;
    }
}
