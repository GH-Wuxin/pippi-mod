using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Models;
using Pippi.PippiCode.Character;
using Pippi.PippiCode.Progression;

namespace Pippi.PippiCode.Powers;

public sealed class SupporterPower : InstancedPippiPower
{
    public override string CustomPackedIconPath => PpWallet.IconPath;
    public override string CustomBigIconPath => PpWallet.IconPath;
    public override Task AfterApplied(Creature? applier, CardModel? source)
    {
        PippiFight.For(Owner)?.MultiplyPp(1 + Amount / 100m, LightMode.For(Owner.Player));
        return Task.CompletedTask;
    }
}
