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

    // A pre-change co-op save can still contain Developer. Keep its replacement
    // consistent in the tooltip and combat without consuming the run's RNG.
    internal int EffectiveBan => Banned == 4 && Owner.RunState.Players.Count > 1
        ? new Rng(Owner.RunState.Rng.Seed ^ Owner.NetId, "Pippi.BanchoBan.Legacy").NextInt(3) + 1
        : Banned;

    public override Task AfterObtained()
    {
        if (Reworked && Banned == 0)
        {
            Banned = new Rng(Owner, Id).NextInt(Owner.RunState.Players.Count > 1 ? 3 : 4) + 1;
            Flash();
        }
        return Task.CompletedTask;
    }

    internal static bool Blocks(Player player, int effect) =>
        player.GetRelic<BanchoBan>() is { Reworked: true, IsMelted: false } gift && gift.EffectiveBan == effect;
}
