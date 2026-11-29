using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using Pippi.PippiCode.Character;
using Pippi.PippiCode.Progression;

namespace Pippi.PippiCode.Powers;

public sealed class SupporterPower : InstancedPippiPower
{
    public override string CustomPackedIconPath => PpWallet.IconPath;
    public override string CustomBigIconPath => PpWallet.IconPath;
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("Multiplier", 1.2m)];

    public override Task AfterApplied(Creature? applier, CardModel? source)
    {
        decimal multiplier = 1 + Amount / 100m;
        DynamicVars["Multiplier"].BaseValue = multiplier;
        PippiFight.For(Owner)?.MultiplyPp(multiplier, LightMode.For(Owner.Player));
        return Task.CompletedTask;
    }
}
