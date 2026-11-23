using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.ValueProps;
using MegaCrit.Sts2.Core.Localization.DynamicVars;

namespace Pippi.PippiCode.Powers;

public sealed class SpunOutModPower : InstancedPippiPower
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DynamicVar("SpinBlock", 10), new DynamicVar("SpinDamage", 16)];
    protected override string SmartDescriptionLocKey
    {
        get
        {
            if (IsMutable)
            {
                DynamicVars["SpinBlock"].BaseValue = Amount >= 2 ? 14 : 10;
                DynamicVars["SpinDamage"].BaseValue = Amount >= 2 ? 22 : 16;
            }
            return base.SmartDescriptionLocKey;
        }
    }

    public override async Task AfterAutoPostPlayPhaseEntered(PlayerChoiceContext choiceContext, Player player)
    {
        if (player != Owner.Player)
            return;
        int spins = 1 + Math.Clamp(player.PlayerCombatState!.Energy, 0, 3);
        for (int i = 0; i < spins && !CombatManager.Instance.IsOverOrEnding && Owner.IsAlive; i++)
        {
            await CreatureCmd.GainBlock(Owner, Amount >= 2 ? 14 : 10, ValueProp.Unpowered, null);
            await CreatureCmd.Damage(choiceContext, CombatState!.HittableEnemies, Amount >= 2 ? 22 : 16,
                ValueProp.Unpowered, Owner, null, null);
        }
    }
}
