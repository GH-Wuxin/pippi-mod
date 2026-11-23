using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Models;

namespace Pippi.PippiCode.Powers;

public sealed class SlashAltPower : TurnLimitedPippiPower
{
    public override bool TryModifyPowerAmountReceived(PowerModel canonicalPower, Creature target,
        decimal amount, Creature? applier, out decimal modifiedAmount)
    {
        modifiedAmount = amount;
        decimal actualGain = Math.Min(amount, BpmPower.MaximumBpm - target.GetPowerAmount<BpmPower>());
        if (target != Owner || canonicalPower is not BpmPower || actualGain < 20 ||
            !CommonCardBudget.IsBest(this) || !CommonCardBudget.TryUseTurn(Owner, "SlashAlt", 1))
            return false;
        // Spend the shared trigger before adding BPM; the added portion cannot recurse.
        modifiedAmount += Math.Min(actualGain, Amount);
        return true;
    }

    public override Task AfterModifyingPowerAmountReceived(PowerModel power)
    {
        TriggersThisTurn++;
        Flash();
        return Task.CompletedTask;
    }
}
