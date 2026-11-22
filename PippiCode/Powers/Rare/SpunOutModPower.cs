using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.ValueProps;

namespace Pippi.PippiCode.Powers;

public sealed class SpunOutModPower : InstancedPippiPower
{
    public override async Task AfterAutoPostPlayPhaseEntered(PlayerChoiceContext choiceContext, Player player)
    {
        if (player != Owner.Player)
            return;
        int spins = 1 + Math.Clamp(player.PlayerCombatState!.Energy, 0, 3);
        for (int i = 0; i < spins && !CombatManager.Instance.IsOverOrEnding && Owner.IsAlive; i++)
        {
            await CreatureCmd.GainBlock(Owner, Amount >= 2 ? 8 : 6, ValueProp.Unpowered, null);
            await CreatureCmd.Damage(choiceContext, CombatState!.HittableEnemies, Amount >= 2 ? 10 : 8,
                ValueProp.Unpowered, Owner, null, null);
        }
    }
}
