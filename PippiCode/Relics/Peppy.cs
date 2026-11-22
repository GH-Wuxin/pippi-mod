using BaseLib.Utils;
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
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.FromPower<BpmPower>(), HoverTipFactory.FromPower<ComboPower>()];

    internal static bool Active(Player? player) => player?.GetRelic<Peppy>() is { IsMelted: false };

    internal static async Task Fuse(Player player)
    {
        if (Fusing[player] || player.GetRelic<OsuStable>() is not { IsMelted: false } stable ||
            player.GetRelic<Lazer>() is not { IsMelted: false } lazer)
            return;
        Fusing[player] = true;
        try
        {
            if (!Active(player))
                await RelicCmd.Replace(stable, ModelDb.Relic<Peppy>().ToMutable());
            else
                await RelicCmd.Remove(stable);
            await RelicCmd.Remove(lazer);
        }
        finally
        {
            Fusing[player] = false;
        }
    }
}
