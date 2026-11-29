using Pippi.PippiCode.Character;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;

namespace Pippi.PippiCode.Powers;

public sealed class NightcoreModPower : InstancedPippiPower
{
    private int _plays;
    internal int VisualProgress => _plays;
    private CardModel? _source;

    public override Task AfterApplied(Creature? applier, CardModel? cardSource)
    {
        _source = cardSource;
        return Task.CompletedTask;
    }

    public override async Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (cardPlay.Player != Owner.Player || !PippiBalance.IsManual(cardPlay))
            return;
        if (_source == cardPlay.Card)
        {
            _source = null;
            return;
        }
        if (++_plays < 4)
        {
            PippiPowerDisplay.Refresh(Owner);
            return;
        }
        _plays = 0;
        Flash();
        PippiPowerDisplay.Signal(Owner, PowerStyle.Nightcore);
        if (Owner.GetPower<ComboPower>() is { } combo)
            await combo.GainCombo(choiceContext, LightMode.For(Owner.Player) ? 12 : 40);
        var targets = CombatState!.HittableEnemies.ToArray();
        await CreatureCmd.Damage(choiceContext, targets, LightMode.For(Owner.Player) ? 5 : 16, ValueProp.Unpowered, Owner, null, null);
        foreach (var target in targets)
            PippiPowerDisplay.Signal(Owner, PowerStyle.Nightcore, hit: target);
    }
}
