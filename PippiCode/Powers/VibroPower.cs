using MegaCrit.Sts2.Core.Entities.Powers;

namespace Pippi.PippiCode.Powers;

public sealed class VibroPower : PippiPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Single;
    public override string CustomPackedIconPath => $"{MainFile.ResPath}/images/ui/bpm.tres";
    public override string CustomBigIconPath => CustomPackedIconPath;
}
