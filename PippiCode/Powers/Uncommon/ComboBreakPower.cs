using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;
using Pippi.PippiCode.Character;

namespace Pippi.PippiCode.Powers;

public sealed class ComboBreakPower : InstancedPippiPower
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new CardsVar(5), new EnergyVar(2)];
    internal int Cards
    {
        get => DynamicVars.Cards.IntValue;
        set => DynamicVars.Cards.BaseValue = value;
    }
    internal int Energy
    {
        get => DynamicVars.Energy.IntValue;
        set => DynamicVars.Energy.BaseValue = value;
    }

    private int _damageDepth;
    private bool _pendingDamage;

    public override Task BeforeDamageReceived(PlayerChoiceContext context, Creature target, decimal amount,
        ValueProp props, Creature? dealer, CardModel? source)
    {
        if (target == Owner)
            _damageDepth++;
        return Task.CompletedTask;
    }

    public override Task AfterCurrentHpChanged(Creature creature, decimal delta)
    {
        if (creature != Owner || delta >= 0)
            return Task.CompletedTask;
        if (_damageDepth == 0)
            return Grant(new BlockingPlayerChoiceContext());
        _pendingDamage = true;
        return Task.CompletedTask;
    }

    public override Task AfterDamageReceivedLate(PlayerChoiceContext context, Creature target, DamageResult result,
        ValueProp props, Creature? dealer, CardModel? source)
    {
        if (target != Owner)
            return Task.CompletedTask;
        _damageDepth = Math.Max(0, _damageDepth - 1);
        return _damageDepth == 0 && _pendingDamage ? Grant(context) : Task.CompletedTask;
    }

    private async Task Grant(PlayerChoiceContext context)
    {
        if (Owner.Player is not { } player || Owner.IsDead)
            return;
        int comboAmount = Amount;
        int cards = Cards;
        int energy = Energy;
        Flash();
        await PowerCmd.Remove(this);
        PippiPowerDisplay.Signal(Owner, PowerStyle.ComboBreak, PowerBeat.Rescue);
        if ((await CardPileCmd.Draw(context, cards, player)).Any())
            PippiPowerDisplay.Signal(Owner, PowerStyle.ComboBreak, PowerBeat.Draw);
        if (player.Creature.GetPower<ComboPower>() is { } combo)
            await combo.GainCombo(context, comboAmount);
        await PlayerCmd.GainEnergy(energy, player);
        PippiPowerDisplay.Signal(Owner, PowerStyle.ComboBreak, PowerBeat.Energy);
    }
}
