using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Models;

namespace Pippi.PippiCode.Powers;

public sealed class SlashAltPower : TurnLimitedPippiPower
{
    public override bool TryModifyPowerAmountReceived(PowerModel canonicalPower, Creature target,
        decimal amount, Creature? applier, out decimal modifiedAmount)
    {
        modifiedAmount = amount;
        if (target != Owner || canonicalPower is not BpmPower || amount <= 0 || TriggersThisTurn > 0 ||
            target.GetPowerAmount<BpmPower>() >= BpmPower.MaximumBpm)
            return false;
        modifiedAmount += Math.Min(amount, Amount);
        return true;
    }

    public override Task AfterModifyingPowerAmountReceived(PowerModel power)
    {
        TriggersThisTurn++;
        Flash();
        return Task.CompletedTask;
    }
}
