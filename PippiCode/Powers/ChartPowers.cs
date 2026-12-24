using BaseLib.Abstracts;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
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
public sealed class ExhaustPpPower : RareBuff { }
public sealed class HitGuardPower : InstancedPippiPower
{
    private bool _oddHit;
    protected override string SmartDescriptionLocKey =>
        IsMutable && Amount >= 2 ? Id.Entry + ".upgradedDescription" : base.SmartDescriptionLocKey;

    // Resolve separately for each hit, before the next hit or retaliation.
    public override Task AfterDamageGiven(PlayerChoiceContext context, Creature? dealer, DamageResult result,
        ValueProp props, Creature target, CardModel? source)
    {
        if (dealer != Owner || target.Side == Owner.Side || source?.Type != CardType.Attack ||
            !props.IsPoweredAttack() || result.TotalDamage <= 0 || Amount <= 0)
            return Task.CompletedTask;
        if (Amount == 1 && (_oddHit = !_oddHit)) return Task.CompletedTask;
        PippiCardFolio.Echo(Owner, "hit_sound");
        return CreatureCmd.GainBlock(Owner, 1, ValueProp.Unpowered, null, fast: true);
    }
}

public sealed class MuscleTopPower : InstancedPippiPower { }

public sealed class CapriccioInBluePower : TemporaryDexterityPower, ICustomPower
{
    public override AbstractModel OriginModel => ModelDb.Card<Cards.CapriccioInBlue>();
    public string CustomPackedIconPath => ModelDb.Power<SpeedPotionPower>().PackedIconPath;
    public string CustomBigIconPath => ModelDb.Power<SpeedPotionPower>().ResolvedBigIconPath;
}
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
public sealed class ParryInkPower : RareBuff
{
    public override async Task AfterDamageReceived(PlayerChoiceContext ctx, Creature target, DamageResult result,
        ValueProp props, Creature? dealer, CardModel? cardSource)
    {
        if (target != Owner || dealer?.Side != CombatSide.Enemy || !props.IsPoweredAttack() ||
            !result.WasFullyBlocked || result.BlockedDamage <= 0 || Owner.GetPower<ComboPower>() is not { } combo)
            return;
        PippiSkillDisplay.SetWear(Owner, SkillStyle.PenDefense, 1, reacted: true);
        await combo.GainCombo(ctx, Amount, null);
    }
}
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
public sealed class SwapCostPower : RareBuff
{
    // Quote the shuffled prices after discounts so that a second discount cannot
    // silently destroy the permutation. Do not change permanent or X costs.
    private Dictionary<CardModel, int>? _quotes;
    private Dictionary<CardModel, int> Quotes => _quotes ??= new(ReferenceEqualityComparer.Instance);
    public override PowerStackType StackType => PowerStackType.Single;

    internal void ShuffleCosts()
    {
        if (Owner.Player is not { PlayerCombatState: { } state } player) return;
        var cards = state.Hand.Cards.Where(c => !c.EnergyCost.CostsX &&
            !c.Keywords.Contains(CardKeyword.Unplayable) && c.EnergyCost.GetWithModifiers(CostModifiers.All) >= 0).ToArray();
        if (cards.Length < 2) return;
        var prices = cards.Select(c => c.EnergyCost.GetWithModifiers(CostModifiers.All)).ToArray();
        var rng = player.RunState.Rng.CombatEnergyCosts;
        for (int i = prices.Length - 1; i > 0; i--)
        {
            int j = rng.NextInt(i + 1);
            (prices[i], prices[j]) = (prices[j], prices[i]);
        }
        for (int i = 0; i < cards.Length; i++) Quotes[cards[i]] = prices[i];
        foreach (var c in cards)
        {
            c.InvokeEnergyCostChanged();
            PippiPowerDisplay.CostRework(c);
        }
    }

    public override bool TryModifyEnergyCostInCombatLate(CardModel card, decimal originalCost, out decimal modifiedCost)
    {
        modifiedCost = Quotes.TryGetValue(card, out int price) ? price : originalCost;
        return modifiedCost != originalCost;
    }

    public override Task AfterCardChangedPiles(CardModel card, PileType oldPileType, AbstractModel? clonedBy)
    {
        if (oldPileType == PileType.Hand && card.Pile?.Type != PileType.Hand && Quotes.Remove(card))
            card.InvokeEnergyCostChanged();
        return Task.CompletedTask;
    }

    public override Task AfterSideTurnEnd(PlayerChoiceContext context, CombatSide side, IEnumerable<Creature> participants)
    {
        if (side == CombatSide.Player && participants.Contains(Owner))
        {
            var reset = Quotes.Keys.ToArray();
            Quotes.Clear();
            foreach (var card in reset) card.InvokeEnergyCostChanged();
        }
        return Task.CompletedTask;
    }
}
public sealed class AutoEchoPower : RareBuff { }
