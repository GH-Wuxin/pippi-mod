using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Random;
using MegaCrit.Sts2.Core.Saves.Runs;
using Pippi.PippiCode.Ancients;

namespace Pippi.PippiCode.Act4;

public sealed class BanchoBan : BanchoGift
{
    protected override string FileName => "gift_ban";
    public override bool HasUponPickupEffect => true;
    [SavedProperty] public int Banned { get; set; }

    public override Task AfterObtained()
    {
        if (Reworked && Banned == 0)
        {
            Banned = new Rng(Owner, Id).NextInt(4) + 1;
            Flash();
        }
        return Task.CompletedTask;
    }

    // Exempt only this player. Shared phase powers still rotate on schedule.
    internal static bool Blocks(Player player, int effect) =>
        player.GetRelic<BanchoBan>() is { Reworked: true, IsMelted: false } gift && gift.Banned == effect;
}
