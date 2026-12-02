using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using Pippi.PippiCode.Character;

namespace Pippi.PippiCode.Powers;

public sealed class BpFiftyPower : RareBuff
{
    public override MegaCrit.Sts2.Core.Entities.Powers.PowerInstanceType InstanceType =>
        LightMode.Current ? MegaCrit.Sts2.Core.Entities.Powers.PowerInstanceType.Instanced : base.InstanceType;
    private int _awarded;
    internal bool VisualCanAward => !LightMode.For(Owner.Player) || _awarded < Amount * 9;
    public override Task AfterCardExhausted(PlayerChoiceContext context, CardModel card, bool causedByEthereal)
    {
        if (card.Owner.Creature.Side == Owner.Side && PippiFight.For(Owner) is { } fight)
        {
            int award = LightMode.For(Owner.Player) ? Math.Clamp(Amount * 9 - _awarded, 0, Amount) : Amount;
            if (award == 0) return Task.CompletedTask;
            _awarded += award;
            fight.AddPowerPp(PowerStyle.BpFifty, award);
            Flash();
            PippiPowerDisplay.Signal(Owner, PowerStyle.BpFifty, value: award);
        }
        return Task.CompletedTask;
    }
}
