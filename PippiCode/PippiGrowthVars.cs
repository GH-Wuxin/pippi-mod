using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;

namespace Pippi.PippiCode;

/// <summary>A q-scaled number with no damage, Dexterity, or other combat modifiers.</summary>
public sealed class PeakValueVar(string name, decimal value, int coefficient, int divisor = 1)
    : DynamicVar(name, value)
{
    public override void UpdateCardPreview(CardModel card, CardPreviewMode previewMode,
        Creature? target, bool runGlobalHooks)
    {
        PreviewValue = BaseValue + (card.IsCanonical || card.Owner is null ? 0 :
            coefficient * (PippiBalance.PeakTier(card.Owner) / Math.Max(1, divisor)));
    }
}

/// <summary>Only the preview grows. BaseValue remains the upgradeable printed base.</summary>
public sealed class PeakDamageVar(decimal damage, int coefficient, int divisor = 1)
    : DamageVar(damage, ValueProp.Move)
{
    public int Coefficient { get; private set; } = coefficient;
    public int Divisor { get; } = Math.Max(1, divisor);

    public void UpgradeCoefficientBy(int amount) => Coefficient += amount;

    public decimal WithPeak(CardModel card) =>
        BaseValue + Coefficient * (PippiBalance.PeakTier(card.Owner) / Divisor);

    public override void UpdateCardPreview(CardModel card, CardPreviewMode previewMode,
        Creature? target, bool runGlobalHooks)
    {
        bool owned = !card.IsCanonical && card.Owner is not null;
        bool useHooks = owned && runGlobalHooks && card.CombatState is not null;
        decimal damage = card is Cards.StrikePippi { RiceActive: true } strike
            ? strike.RiceHit : owned ? WithPeak(card) : BaseValue;
        if (damage == BaseValue)
        {
            base.UpdateCardPreview(card, previewMode, target, useHooks);
            return;
        }

        // Keep the card's printed and enchanted base intact while the native preview
        // applies target-specific block, redirection and HP-loss limits to the scaled hit.
        if (card.Enchantment is not null)
            base.UpdateCardPreview(card, previewMode, target, false);
        var scaledHit = new DamageVar(damage, Props);
        scaledHit.UpdateCardPreview(card, previewMode, target, useHooks);
        PreviewValue = scaledHit.PreviewValue;
    }
}

/// <summary>
/// Displays the first block grant with the current, still-available growth. Multi-hit
/// cards can keep their ordinary BlockVar and add a named FirstBlock GrowthBlockVar.
/// </summary>
public sealed class GrowthBlockVar : BlockVar
{
    public bool HalfGrowth { get; }

    public GrowthBlockVar(decimal block, bool halfGrowth = false)
        : this("Block", block, halfGrowth) { }

    public GrowthBlockVar(string name, decimal block, bool halfGrowth = false)
        : base(name, block, ValueProp.Move) => HalfGrowth = halfGrowth;

    public override void UpdateCardPreview(CardModel card, CardPreviewMode previewMode,
        Creature? target, bool runGlobalHooks)
    {
        base.UpdateCardPreview(card, previewMode, target, false);
        if (card.IsCanonical || card.Owner is null)
            return;
        decimal value = BaseValue + PippiBalance.AvailableGrowth(card, HalfGrowth);
        if (runGlobalHooks && card.CombatState is not null)
        {
            PreviewValue = Hook.ModifyBlock(card.CombatState, card.Owner.Creature, value,
                Props, card, null, out _);
        }
        else
        {
            if (card.Enchantment is { } enchantment)
            {
                value += enchantment.EnchantBlockAdditive(value);
                value *= enchantment.EnchantBlockMultiplicative(value);
            }
            PreviewValue = value;
        }
    }
}
