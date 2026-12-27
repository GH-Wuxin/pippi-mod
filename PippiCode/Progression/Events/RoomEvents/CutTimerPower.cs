using MegaCrit.Sts2.Core.Entities.Powers;
using Pippi.PippiCode.Powers;

namespace Pippi.PippiCode.Progression.Events;

public sealed class CutTimerPower : PippiPower
{
    public override PowerStackType StackType => PowerStackType.Counter;
    public override PowerType Type => PowerType.Buff;
    protected override string SmartDescriptionLocKey => Id.Entry + (Amount == 1 ? ".last" : ".smartDescription");

    internal void SetRemaining(int turns)
    {
        if (Amount != turns) SetAmount(turns);
        if (turns == 1) Flash();
    }
}
