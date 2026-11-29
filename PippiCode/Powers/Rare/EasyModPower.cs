using Pippi.PippiCode.Character;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.ValueProps;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;

namespace Pippi.PippiCode.Powers;

public sealed class EasyModPower : RareBuff
{
    public override bool ShouldDie(Creature creature) => creature != Owner || Amount <= 0;

    public override async Task AfterPreventingDeath(Creature creature)
    {
        if (creature != Owner || creature.CurrentHp > 0)
            return;
        Flash();
        await PowerCmd.Decrement(this);
        await CreatureCmd.Heal(creature, LightMode.For(creature.Player) ? Math.Max(1, creature.MaxHp / 4) : creature.MaxHp);
        PippiPowerDisplay.Signal(creature, PowerStyle.Easy, PowerBeat.Rescue);
        await CreatureCmd.GainBlock(creature, LightMode.For(creature.Player) ? 8 : 18, ValueProp.Unpowered, null);
    }
}
