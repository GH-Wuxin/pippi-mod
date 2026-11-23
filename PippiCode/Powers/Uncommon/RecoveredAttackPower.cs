using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Models;
using Pippi.PippiCode.Character;

namespace Pippi.PippiCode.Powers;

public sealed class RecoveredAttackPower : InstancedPippiPower
{
    internal CardModel? Card { get; set; }

    public override CardLocation ModifyCardPlayResultLocation(CardModel card, bool isAutoPlay, ResourceInfo resources, CardLocation location)
    {
        if (card == Card)
            location.pileType = PileType.Exhaust;
        return location;
    }

    public override Task BeforeCardPlayed(CardPlay cardPlay)
    {
        if (cardPlay.Card != Card || !PippiBalance.FirstResolution(cardPlay))
            return Task.CompletedTask;
        // Reserve the victory payout before a possible killing blow. The native play pipeline moves the card after all replays.
        PippiFight.For(Owner)?.AddCardPp(Amount);
        return PowerCmd.Remove(this);
    }
}
