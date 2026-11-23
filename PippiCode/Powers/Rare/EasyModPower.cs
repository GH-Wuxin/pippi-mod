using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.ValueProps;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;

namespace Pippi.PippiCode.Powers;

public sealed class EasyModPower : RareBuff
{
    public override bool ShouldDie(Creature creature) =>
        creature != Owner || Amount <= 0 || creature.HasPower<NoFailModPower>();

    public override async Task AfterPreventingDeath(Creature creature)
    {
        Flash();
        // Install the shared protection before another segment of the same attack can spend a second revive.
        await PowerCmd.Apply<NoFailModPower>(new ThrowingPlayerChoiceContext(), creature, 1, creature, null);
        await PowerCmd.Decrement(this);
        await CreatureCmd.Heal(creature, 18);
        await CreatureCmd.GainBlock(creature, 18, ValueProp.Unpowered, null);
    }
}
