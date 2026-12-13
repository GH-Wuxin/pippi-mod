using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using Pippi.PippiCode.Cards;
using Pippi.PippiCode.Character;

namespace Pippi.PippiCode.Powers;

public sealed class MuscleMemoryPower : PippiPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;

    private CardPlay? _pending;

    public override Task BeforeCardPlayed(CardPlay play)
    {
        // Reserve before nested plays start: Auto + Replay use one slot,
        // and acquiring a second copy cannot refresh this player's budget.
        if (play.Player == Owner.Player && play.Card is not MuscleMemory && !PippiBalance.IsManual(play) &&
            CommonCardBudget.TryUseTurn(Owner, nameof(MuscleMemoryPower), 1))
            _pending = play;
        return Task.CompletedTask;
    }

    public override async Task AfterCardPlayed(PlayerChoiceContext context, CardPlay play)
    {
        if (!ReferenceEquals(play, _pending)) return;
        _pending = null;
        if (!Owner.IsAlive) return;

        int amount = Math.Min(Amount, BpmPower.Cap(Owner) - Owner.GetPowerAmount<BpmPower>());
        if (amount <= 0) return;
        Flash();
        await PowerCmd.Apply<BpmPower>(context, Owner, amount, Owner, play.Card);
        if (!PippiCardFolio.Echo(Owner, "muscle_memory"))
            PippiPowerDisplay.Signal(Owner, PowerStyle.AiNoSukima);
    }
}
