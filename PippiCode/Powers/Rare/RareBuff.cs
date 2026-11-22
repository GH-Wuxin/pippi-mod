using MegaCrit.Sts2.Core.Entities.Powers;

namespace Pippi.PippiCode.Powers;

public abstract class RareBuff : PippiPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;
}
