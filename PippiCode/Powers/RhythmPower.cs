using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.Localization.DynamicVars;

namespace Pippi.PippiCode.Powers;

/// <summary>Legacy save ID only. Combat setup removes the retired shield-growth marker.</summary>
public sealed class RhythmPower : PippiPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;
    public override int DisplayAmount => IsMutable && Owner?.Player is { } player ? PippiBalance.Growth(player) : 0;
    public override string CustomPackedIconPath => $"{MainFile.ResPath}/images/powers/rhythm_power.png";
    public override string CustomBigIconPath => $"{MainFile.ResPath}/images/powers/big/rhythm_power.png";

    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("Growth", 0)];

    protected override string SmartDescriptionLocKey
    {
        get
        {
            if (IsMutable)
                DynamicVars["Growth"].BaseValue = DisplayAmount;
            return base.SmartDescriptionLocKey;
        }
    }

    internal void RefreshDisplay() => InvokeDisplayAmountChanged();
}
