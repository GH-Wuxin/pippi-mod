using Pippi.PippiCode.Character;
using BaseLib.Utils;
using HarmonyLib;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;

namespace Pippi.PippiCode.Powers;

internal static class BeatmapBuffer
{
    private static readonly SpireField<BufferPower, int> Temporary = new(() => 0);

    internal static int Count(BufferPower? buffer) => buffer is null ? 0 : Temporary[buffer];

    internal static async Task Grant(PlayerChoiceContext context, CardModel card)
    {
        var creature = card.Owner.Creature;
        int before = creature.GetPowerAmount<BufferPower>();
        await PowerCmd.Apply<BufferPower>(context, creature, LightMode.For(card.Owner) ? 3 : 9999, creature, card);
        if (creature.GetPower<BufferPower>() is { } buffer)
        {
            Temporary[buffer] += Math.Max(0, buffer.Amount - before);
            PippiSkillDisplay.SetWear(creature, SkillStyle.Unforgiving, Temporary[buffer]);
            PippiPowerDisplay.Refresh(creature);
        }
    }

    // Ordinary Buffer gained before or after the card survives. Removed/recreated powers have distinct identities.
    [HarmonyPatch(typeof(PowerModel), nameof(PowerModel.SetAmount))]
    private static class SpendTemporaryFirst
    {
        private static void Prefix(PowerModel __instance, int amount)
        {
            if (__instance is BufferPower buffer && amount < buffer.Amount && Temporary[buffer] > 0)
            {
                Temporary[buffer] = Math.Max(0, Temporary[buffer] - (buffer.Amount - amount));
                PippiSkillDisplay.SetWear(buffer.Owner, SkillStyle.Unforgiving, Temporary[buffer], reacted: true);
            }
        }
    }

    internal static Task Expire(IEnumerable<Creature> participants)
    {
        List<Task>? removals = null;
        foreach (var creature in participants)
        {
            if (creature.GetPower<BufferPower>() is not { } buffer || Temporary[buffer] <= 0)
                continue;
            int ordinary = Math.Max(0, buffer.Amount - Temporary[buffer]);
            Temporary[buffer] = 0;
            PippiSkillDisplay.SetWear(creature, SkillStyle.Unforgiving, 0);
            // At this boundary start-of-turn effects must already see only the ordinary stacks.
            // Native Remove detaches the power synchronously before its animation wait.
            if (ordinary == 0)
                (removals ??= []).Add(PowerCmd.Remove(buffer));
            else
                buffer.SetAmount(ordinary);
            PippiPowerDisplay.Refresh(creature);
        }
        return removals is null ? Task.CompletedTask : Task.WhenAll(removals);
    }
}
