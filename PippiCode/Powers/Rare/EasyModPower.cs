using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.ValueProps;

namespace Pippi.PippiCode.Powers;

public sealed class EasyModPower : RareBuff
{
    public override bool ShouldDie(Creature creature) => creature != Owner || Amount <= 0;

    public override async Task AfterPreventingDeath(Creature creature)
    {
        Flash();
        await PowerCmd.Decrement(this);
        await CreatureCmd.Heal(creature, 18);
        await CreatureCmd.GainBlock(creature, 18, ValueProp.Unpowered, null);
    }
}
