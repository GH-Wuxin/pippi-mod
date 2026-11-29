using Pippi.PippiCode.Character;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Models;

namespace Pippi.PippiCode.Powers;

public sealed class SlashAltPower : TurnLimitedPippiPower
{
    public override bool TryModifyPowerAmountReceived(PowerModel canonicalPower, Creature target,
        decimal amount, Creature? applier, out decimal modifiedAmount)
    {
        modifiedAmount = amount;
        if (target != Owner || canonicalPower is not BpmPower || amount <= 0 ||
            !CommonCardBudget.IsBest(this))
            return false;
        decimal actualGain = Math.Min(amount, (LightMode.For(Owner.Player) ? 400 : BpmPower.MaximumBpm) - Owner.GetPowerAmount<BpmPower>());
        if (actualGain <= 0 || !CommonCardBudget.TryUseTurn(Owner, "SlashAlt", 1))
            return false;
        modifiedAmount += LightMode.For(Owner.Player) ? Math.Min(20, actualGain) : actualGain;
        return true;
    }

    public override Task AfterModifyingPowerAmountReceived(PowerModel power)
    {
        Flash();
        PippiPowerDisplay.Signal(Owner, PowerStyle.SlashAlt);
        return Task.CompletedTask;
    }
}
