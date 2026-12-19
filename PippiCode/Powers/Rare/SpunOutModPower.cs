using Pippi.PippiCode.Character;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.ValueProps;
using MegaCrit.Sts2.Core.Localization.DynamicVars;

namespace Pippi.PippiCode.Powers;

public sealed class SpunOutModPower : InstancedPippiPower
{
    private int SpinBlock => Amount >= 2 ? 9 : 7;
    private int SpinDamage => LightMode.For(Owner.Player) ? (Amount >= 2 ? 6 : 4) : (Amount >= 2 ? 40 : 30);
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DynamicVar("SpinBlock", 7), new DynamicVar("SpinDamage", 30), new DynamicVar("Spins", 0)];
    protected override string SmartDescriptionLocKey
    {
        get
        {
            if (IsMutable)
            {
                DynamicVars["SpinBlock"].BaseValue = SpinBlock;
                DynamicVars["SpinDamage"].BaseValue = SpinDamage;
                if (Owner?.Player?.PlayerCombatState is { Energy: > 0 } state && !LightMode.For(Owner.Player))
                {
                    DynamicVars["Spins"].BaseValue = state.Energy;
                    return Id.Entry + ".liveDescription";
                }
            }
            return base.SmartDescriptionLocKey;
        }
    }

    public override async Task AfterAutoPostPlayPhaseEntered(PlayerChoiceContext choiceContext, Player player)
    {
        if (player != Owner.Player)
            return;
        int spins = (LightMode.For(player) ? 1 : 0) + player.PlayerCombatState!.Energy;
        for (int i = 0; i < spins && !CombatManager.Instance.IsOverOrEnding && Owner.IsAlive; i++)
        {
            PippiPowerDisplay.Signal(Owner, PowerStyle.SpunOut, value: i + 1);
            if (LightMode.For(Owner.Player)) await PippiCombatAnimations.GainBlockWithCustomVisual(Owner, SpinBlock);
            var hits = await CreatureCmd.Damage(choiceContext, CombatState!.HittableEnemies, SpinDamage,
                ValueProp.Unpowered, Owner, null, null);
            foreach (var hit in hits)
                PippiPowerDisplay.Signal(Owner, PowerStyle.SpunOut, PowerBeat.Spent, hit.Receiver, i + 1);
        }
    }
}
