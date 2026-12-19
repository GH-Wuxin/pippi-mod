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

    public override async Task AfterCardPlayed(PlayerChoiceContext context, CardPlay play)
    {
        if (!Owner.IsAlive || play.Player != Owner.Player || play.Card is MuscleMemory ||
            PippiBalance.IsManual(play)) return;

        int amount = Math.Min(Amount, BpmPower.Cap(Owner) - Owner.GetPowerAmount<BpmPower>());
        if (amount <= 0) return;
        Flash();
        await PowerCmd.Apply<BpmPower>(context, Owner, amount, Owner, play.Card);
        if (!PippiCardFolio.Echo(Owner, "muscle_memory"))
            PippiPowerDisplay.Signal(Owner, PowerStyle.AiNoSukima);
    }
}
