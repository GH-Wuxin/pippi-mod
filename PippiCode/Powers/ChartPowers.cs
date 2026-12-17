using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;
using Pippi.PippiCode.Character;

namespace Pippi.PippiCode.Powers;

public sealed class GapChordPower : RareBuff { }
public sealed class ChimeraPower : RareBuff { }
public sealed class PrayerPower : RareBuff { }
public sealed class AltDrawPower : RareBuff { }
public sealed class SpinWavePower : RareBuff { }
public sealed class BreakGuardPower : RareBuff { }
public sealed class SliderEncorePower : RareBuff { }
public sealed class EmberGuardPower : RareBuff { }
public sealed class ComposePower : RareBuff { }
public sealed class ExhaustPpPower : RareBuff { }
public sealed class HitGuardPower : RareBuff
{
    // Resolve separately for each hit, before the next hit or retaliation.
    public override Task AfterDamageGiven(PlayerChoiceContext context, Creature? dealer, DamageResult result,
        ValueProp props, Creature target, CardModel? source)
    {
        if (dealer != Owner || target.Side == Owner.Side || source?.Type != CardType.Attack ||
            !props.IsPoweredAttack() || result.TotalDamage <= 0 || Amount <= 0)
            return Task.CompletedTask;
        PippiCardFolio.Echo(Owner, "hit_sound");
        return CreatureCmd.GainBlock(Owner, Amount, ValueProp.Unpowered, null, fast: true);
    }
}

public sealed class MuscleTopPower : InstancedPippiPower { }
public sealed class CrescendoPower : RareBuff { }
public sealed class MarginMarkPower : InstancedPippiPower
{
    public override PowerType Type => PowerType.Debuff;
}

public sealed class FirstBeatPower : RareBuff { }
public sealed class ParryInkPower : RareBuff { }
public sealed class ParryPlayPower : RareBuff { }
public sealed class CrossHundredPower : RareBuff { }
public sealed class SwapCostPower : RareBuff { }
public sealed class AutoEchoPower : RareBuff { }
