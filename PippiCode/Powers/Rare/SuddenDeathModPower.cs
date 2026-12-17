using Pippi.PippiCode.Character;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;

namespace Pippi.PippiCode.Powers;

public sealed class SuddenDeathModPower : RareBuff
{
    private CardModel? _manualAttack;
    private int _lastLightTurn = -1;
    private readonly HashSet<CardModel> _queued = new(ReferenceEqualityComparer.Instance);
    internal bool VisualReady => !LightMode.For(Owner.Player) || _lastLightTurn != Owner.Player?.PlayerCombatState?.TurnNumber;

    public override CardLocation ModifyCardPlayResultLocation(CardModel card, bool isAutoPlay, ResourceInfo resources, CardLocation cardLocation)
    {
        if (card.Owner == Owner.Player)
            _manualAttack = (LightMode.For(Owner.Player) || (!isAutoPlay && !card.IsDupe)) && card.Type == CardType.Attack &&
                (!LightMode.For(Owner.Player) || _lastLightTurn != Owner.Player!.PlayerCombatState!.TurnNumber) ? card : null;
        return cardLocation;
    }

    public override int ModifyCardPlayCount(CardModel card, Creature? target, int playCount) =>
        card == _manualAttack ? playCount + Amount : playCount;

    public override Task AfterModifyingCardPlayCount(CardModel card)
    {
        if (card == _manualAttack)
            _queued.Add(card);
        if (card == _manualAttack && LightMode.For(Owner.Player))
        {
            _lastLightTurn = Owner.Player!.PlayerCombatState!.TurnNumber;
            _manualAttack = null;
        }
        return Task.CompletedTask;
    }

    public override Task BeforeCardPlayed(CardPlay play)
    {
        if (_queued.Contains(play.Card))
        {
            if (!play.IsFirstInSeries && play.PlayIndex <= Amount)
                PippiPowerDisplay.BeginSuddenDeathReplay(Owner, play.Card);
            if (play.IsLastInSeries)
                _queued.Remove(play.Card);
        }
        return Task.CompletedTask;
    }

    public override Task AfterCardPlayed(PlayerChoiceContext context, CardPlay play)
    {
        PippiPowerDisplay.EndSuddenDeathReplay(Owner, play.Card);
        return Task.CompletedTask;
    }

    public override Task AfterDamageGiven(PlayerChoiceContext context, Creature? dealer, DamageResult result,
        ValueProp props, Creature target, CardModel? cardSource)
    {
        if (dealer == Owner && result.Receiver.Side != Owner.Side)
            PippiPowerDisplay.ShowSuddenDeathReplayHit(Owner, cardSource, result.Receiver);
        return Task.CompletedTask;
    }

    public override Task AfterCurrentHpChanged(Creature creature, decimal delta) =>
        creature == Owner && delta < 0 ? PowerCmd.Remove(this) : Task.CompletedTask;
}
