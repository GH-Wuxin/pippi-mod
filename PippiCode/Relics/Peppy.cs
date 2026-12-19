using System.Runtime.CompilerServices;
using BaseLib.Utils;
using HarmonyLib;
using MegaCrit.Sts2.Core.Nodes.Relics;
using Pippi.PippiCode.Progression;
using Pippi.PippiCode.Character;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models;
using Pippi.PippiCode.Powers;

namespace Pippi.PippiCode.Relics;

public sealed class Peppy : PippiRelic
{
    private static readonly SpireField<Player, bool> Fusing = new(() => false);
    public override RelicRarity Rarity => RelicRarity.Event;
    protected override IEnumerable<IHoverTip> ExtraHoverTips => LightMode.Current
        ? [HoverTipFactory.FromPower<ComboPower>()]
        : [HoverTipFactory.FromPower<BpmPower>(), HoverTipFactory.FromPower<ComboPower>()];

    public override Task BeforeHandDraw(Player player, MegaCrit.Sts2.Core.GameActions.Multiplayer.PlayerChoiceContext context,
        MegaCrit.Sts2.Core.Combat.ICombatState combatState)
    {
        if (player != Owner || player.Creature.IsDead || LightMode.For(player)) return Task.CompletedTask;
        return PowerCmd.Apply<BpmPower>(context, player.Creature, 15, player.Creature, null);
    }

    internal static bool Active(Player? player) => player?.GetRelic<Peppy>() is { IsMelted: false };

    // The reward keeps the original instance and requests a second animation
    // after AfterObtained has returned. Redirect just those two consumed objects.
    private static readonly ConditionalWeakTable<RelicModel, RelicModel> FusedInto = new();

    [HarmonyPatch(typeof(NRelicInventory), nameof(NRelicInventory.AnimateRelic))]
    private static class AnimateFusion
    {
        private static bool Prefix(NRelicInventory __instance, ref RelicModel relic)
        {
            if (relic is not (OsuStable or Lazer) || !FusedInto.TryGetValue(relic, out var result)) return true;
            relic = result;
            return __instance.RelicNodes.Any(node => ReferenceEquals(node.Relic.Model, result));
        }
    }

    public override Task AfterObtained()
    {
        LazerStory.Relic(Owner, "PEPPY");
        return Task.CompletedTask;
    }

    internal static async Task Fuse(RelicModel acquired)
    {
        var player = acquired.Owner;
        if (Fusing[player]) return;
        if (player.GetRelic<OsuStable>() is not { IsMelted: false } stable ||
            player.GetRelic<Lazer>() is not { IsMelted: false } lazer)
        {
            LazerStory.Relic(player, acquired is Lazer ? "LAZER" : "STABLE");
            return;
        }
        Fusing[player] = true;
        try
        {
            var result = player.GetRelic<Peppy>();
            if (result is not { IsMelted: false })
            {
                result = (Peppy)ModelDb.Relic<Peppy>().ToMutable();
                await RelicCmd.Replace(stable, result);
            }
            else
                await RelicCmd.Remove(stable);
            await RelicCmd.Remove(lazer);
            FusedInto.AddOrUpdate(stable, result);
            FusedInto.AddOrUpdate(lazer, result);
        }
        finally
        {
            Fusing[player] = false;
        }
    }
}
