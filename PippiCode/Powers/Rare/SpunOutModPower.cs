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
    private int SpinBlock => LightMode.For(Owner.Player) ? (Amount >= 2 ? 9 : 7) : (Amount >= 2 ? 10 : 8);
    private int SpinDamage => LightMode.For(Owner.Player) ? (Amount >= 2 ? 6 : 4) : (Amount >= 2 ? 16 : 12);
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DynamicVar("SpinBlock", 8), new DynamicVar("SpinDamage", 12)];
    protected override string SmartDescriptionLocKey
    {
        get
        {
            if (IsMutable)
            {
                DynamicVars["SpinBlock"].BaseValue = SpinBlock;
                DynamicVars["SpinDamage"].BaseValue = SpinDamage;
            }
            return base.SmartDescriptionLocKey;
        }
    }

    public override async Task AfterAutoPostPlayPhaseEntered(PlayerChoiceContext choiceContext, Player player)
    {
        if (player != Owner.Player)
            return;
        int spins = 1 + player.PlayerCombatState!.Energy;
        for (int i = 0; i < spins && !CombatManager.Instance.IsOverOrEnding && Owner.IsAlive; i++)
        {
            PippiPowerDisplay.Signal(Owner, PowerStyle.SpunOut, value: i + 1);
            await PippiCombatAnimations.GainBlockWithCustomVisual(Owner, SpinBlock);
            var hits = await CreatureCmd.Damage(choiceContext, CombatState!.HittableEnemies, SpinDamage,
                ValueProp.Unpowered, Owner, null, null);
            foreach (var hit in hits)
                PippiPowerDisplay.Signal(Owner, PowerStyle.SpunOut, PowerBeat.Spent, hit.Receiver, i + 1);
        }
    }
}
