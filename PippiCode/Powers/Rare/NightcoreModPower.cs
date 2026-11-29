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
            return;
        _plays = 0;
        Flash();
        if (Owner.GetPower<ComboPower>() is { } combo)
            await combo.GainCombo(choiceContext, LightMode.For(Owner.Player) ? 12 : 40);
        await CreatureCmd.Damage(choiceContext, CombatState!.HittableEnemies, LightMode.For(Owner.Player) ? 5 : 16, ValueProp.Unpowered, Owner, null, null);
    }
}
