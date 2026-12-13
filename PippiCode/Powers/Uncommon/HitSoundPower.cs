using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;
using Pippi.PippiCode.Character;

namespace Pippi.PippiCode.Powers;

public sealed class HitSoundPower : PippiPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;

    public override async Task AfterDamageGiven(PlayerChoiceContext context, Creature? dealer, DamageResult result,
        ValueProp props, Creature target, CardModel? cardSource)
    {
        // Unlike a generic damage trigger, neither Spun Out nor Juggernaut
        // can use this guard to recursively fire another round of damage.
        if (dealer != Owner || !Owner.IsAlive || target.Side == Owner.Side ||
            cardSource?.Type != CardType.Attack || !props.IsPoweredAttack() || result.TotalDamage <= 0 ||
            !CommonCardBudget.TryUseTurn(Owner, nameof(HitSoundPower), 3)) return;

        Flash();
        await CreatureCmd.GainBlock(Owner, Math.Min(Amount, 10_000_000), ValueProp.Unpowered, null, fast: true);
        if (!PippiCardFolio.Echo(Owner, "hit_sound", target))
            PippiPowerDisplay.Signal(Owner, PowerStyle.Burst, hit: target);
    }
}
