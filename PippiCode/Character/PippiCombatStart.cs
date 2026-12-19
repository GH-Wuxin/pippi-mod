using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.Models;
using HarmonyLib;
using Pippi.PippiCode.Powers;

namespace Pippi.PippiCode.Character;

[HarmonyPatch(typeof(Hook), nameof(Hook.BeforeCombatStart))]
internal static class PippiCombatStart
{
    private static void Prefix(ICombatState combatState) => PippiFight.Start(combatState);

    private static void Postfix(ICombatState combatState, ref Task __result) =>
        __result = EnsurePowersAfter(__result, combatState.Players.Select(player => player.Creature));

    internal static async Task EnsurePowersAfter(Task previous, IEnumerable<Creature> creatures)
    {
        await previous;
        var context = new ThrowingPlayerChoiceContext();
        foreach (var creature in creatures)
        {
            if (creature.Player is not { } player || creature.IsDead)
                continue;
            await BlueZenithPower.Sync(context, player);
            if (player.Character is not Pippi)
                continue;
            // Retire the old display model, including battles resumed from an older build.
            if (!LightMode.For(player) && creature.GetPower<RhythmPower>() is { } retired)
                await PowerCmd.Remove(retired);
            if (!creature.HasPower<BpmPower>())
                await PowerCmd.Apply<BpmPower>(context, creature,
                    creature.HasPower<FreedomDivePower>() ? FreedomDivePower.Floor : BpmPower.StartingBpm, creature, null);
            if (!creature.HasPower<ComboPower>())
            {
                await PowerCmd.Apply<ComboPower>(context, creature, 1, creature, null);
                PippiFight.RefreshHandCosts(creature.Player);
            }
            if (PippiFight.For(creature)?.FullComboUnlocked == true && !creature.HasPower<FullComboPower>())
                await PowerCmd.Apply<FullComboPower>(context, creature, 1, creature, null);
        }
    }
}

[HarmonyPatch(typeof(Hook), nameof(Hook.BeforeSideTurnStart))]
internal static class PippiTurnStart
{
    private static void Prefix(CombatSide side, IReadOnlyList<Creature> participants, out Task __state) =>
        __state = side == CombatSide.Player ? UnforgivingShellPower.Expire(participants) : Task.CompletedTask;

    private static void Postfix(CombatSide side, IReadOnlyList<Creature> participants, Task __state, ref Task __result)
    {
        if (side == CombatSide.Player)
            __result = PippiCombatStart.EnsurePowersAfter(
                __state.IsCompletedSuccessfully ? __result : Task.WhenAll(__state, __result), participants);
    }
}
