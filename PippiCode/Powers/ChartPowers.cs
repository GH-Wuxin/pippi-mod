using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Combat;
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
public sealed class ChimeraPower : RareBuff
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DynamicVar("BonusHits", 0)];
    protected override string SmartDescriptionLocKey
    {
        get
        {
            if (IsMutable && Owner?.Player is { PlayerCombatState: not null } player && !LightMode.For(player) &&
                ChartRules.For(player).ChimeraHits is > 0 and var hits)
            {
                DynamicVars["BonusHits"].BaseValue = hits;
                return Id.Entry + ".liveDescription";
            }
            return base.SmartDescriptionLocKey;
        }
    }
}
public sealed class PrayerPower : RareBuff { }
public sealed class AltDrawPower : RareBuff { }
public sealed class SpinWavePower : RareBuff { }
public sealed class BreakGuardPower : RareBuff { }
public sealed class SliderEncorePower : RareBuff { }
public sealed class EmberGuardPower : RareBuff { }
public sealed class ComposePower : RareBuff { }
public sealed class VibroPower : RareBuff
{
    public override string CustomPackedIconPath => ModelDb.Power<BpmPower>().CustomPackedIconPath;
    public override string CustomBigIconPath => ModelDb.Power<BpmPower>().CustomBigIconPath;
}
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

// Retain the existing Light power identity and apply the mitigation after Block
// and damage reassignment, but before late caps such as No Fail.
public sealed class FirstBeatPower : RareBuff
{
    public override decimal ModifyHpLostAfterOsty(Creature target, decimal amount, ValueProp props,
        Creature? dealer, CardModel? cardSource, DamagePreviewTiming timing) =>
        target == Owner && amount > 0 && LightMode.For(Owner.Player)
            ? Math.Max(0, amount - Amount)
            : amount;

    public override Task AfterModifyingHpLostAfterOsty()
    {
        Flash();
        return Task.CompletedTask;
    }
}
public sealed class ParryInkPower : RareBuff { }
public sealed class ParryPlayPower : RareBuff { }
public sealed class CrossHundredPower : RareBuff
{
    // Only count Combo received after the Power was played. Spending, damage,
    // turn changes and already-held Combo don't touch this separate progress.
    private int _progress;

    internal int RecordGain(int gained)
    {
        int total = _progress + gained;
        _progress = total % 100;
        return total / 100;
    }
}
public sealed class SwapCostPower : RareBuff { }
public sealed class AutoEchoPower : RareBuff { }
