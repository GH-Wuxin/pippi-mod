using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;
using Pippi.PippiCode.Character;

namespace Pippi.PippiCode.Powers;

// Each play keeps its own remaining turns and number of cards, including mixed upgrades.
public sealed class MarathonPower : InstancedPippiPower
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new CardsVar(1)];
    public override decimal ModifyHandDraw(Player player, decimal count) =>
        player == Owner.Player ? count + DynamicVars.Cards.IntValue : count;

    public override Task AfterModifyingHandDraw()
    {
        Flash();
        return PowerCmd.Decrement(this);
    }
}

// Keep each Light copy's strength and remaining turns independent.
public sealed class MarathonBlockPower : InstancedPippiPower
{
    public override string CustomPackedIconPath => $"{MainFile.ResPath}/images/powers/marathon_power.png";
    public override string CustomBigIconPath => $"{MainFile.ResPath}/images/powers/big/marathon_power.png";
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("TurnBlock", 9)];

    public override async Task BeforeHandDraw(Player player, PlayerChoiceContext context, ICombatState combatState)
    {
        if (player != Owner.Player || Amount <= 0) return;
        Flash();
        await CreatureCmd.GainBlock(Owner, DynamicVars["TurnBlock"].IntValue, ValueProp.Unpowered, null, fast: true);
        await PowerCmd.Decrement(this);
    }
}

// Amount is the promised BPM per turn. Additive stacks keep even X=0+ independent of future energy.
public sealed class LongStreamPracticePower : RareBuff
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("Combo", 0)];
    protected override string SmartDescriptionLocKey
    {
        get
        {
            if (IsMutable) DynamicVars["Combo"].BaseValue = Amount * 2;
            return base.SmartDescriptionLocKey;
        }
    }

    public override async Task BeforeHandDraw(Player player, PlayerChoiceContext context, ICombatState combatState)
    {
        if (player != Owner.Player || Amount <= 0) return;
        int bpm = Amount;
        Flash();
        await PowerCmd.Apply<BpmPower>(context, Owner, bpm, Owner, null);
        if (Owner.GetPower<ComboPower>() is { } combo)
            await combo.GainCombo(context, bpm * 2);
    }
}

public sealed class NightcoreReservePower : RareBuff
{
    public override string CustomPackedIconPath => $"{MainFile.ResPath}/images/powers/nightcore_mod_power.png";
    public override string CustomBigIconPath => $"{MainFile.ResPath}/images/powers/big/nightcore_mod_power.png";

    public override async Task BeforeHandDraw(Player player, PlayerChoiceContext context, ICombatState combatState)
    {
        if (player != Owner.Player) return;
        Flash();
        await PowerCmd.Apply<BpmPower>(context, Owner, Amount, Owner, null);
        PippiPowerDisplay.Signal(Owner, PowerStyle.Nightcore);
        await PowerCmd.Remove(this);
    }
}
