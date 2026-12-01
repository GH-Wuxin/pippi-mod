using BaseLib.Utils;
using HarmonyLib;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Random;
using MegaCrit.Sts2.Core.ValueProps;
using Pippi.PippiCode.Character;
using Pippi.PippiCode.Powers;
using Pippi.PippiCode.Relics;

namespace Pippi.PippiCode.Ancients;

public abstract class TwinRelic : PippiRelic
{
    public override RelicRarity Rarity => RelicRarity.Ancient;
    protected bool Light => LightMode.For(Owner);
    protected int Turn => Owner.PlayerCombatState?.TurnNumber ?? 0;

    protected CardSelectorPrefs Choose(int min, int max) =>
        new(SelectionScreenPrompt, min, max) { Cancelable = min == 0, RequireManualConfirmation = true };

    protected Task GainBpm(PlayerChoiceContext context, int amount) =>
        Owner.Creature.HasPower<BpmPower>()
            ? PowerCmd.Apply<BpmPower>(context, Owner.Creature, amount, Owner.Creature, null)
            : Task.CompletedTask;

    protected Task GainCombo(PlayerChoiceContext context, int amount, CardModel card) =>
        Owner.Creature.GetPower<ComboPower>() is { } combo
            ? combo.GainCombo(context, amount, card)
            : Task.CompletedTask;

    protected Task LoseHp(int amount) =>
        CreatureCmd.Damage(new ThrowingPlayerChoiceContext(), Owner.Creature, amount, ValueProp.Unpowered, null, null);

    protected List<CardModel> RollCards(Rng rng, CardType type, int count, Func<CardModel, bool>? filter = null)
    {
        var available = ModelDb.CardPool<PippiCardPool>().AllCards
            .Where(card => card.Type == type && card.Rarity is CardRarity.Common or CardRarity.Uncommon or CardRarity.Rare)
            .Where(card => filter?.Invoke(card) ?? true)
            .OrderBy(card => card.Id.Entry, StringComparer.Ordinal).ToList();
        List<CardModel> cards = [];
        while (cards.Count < count && available.Count > 0)
        {
            int index = rng.NextInt(available.Count);
            cards.Add(Owner.RunState.CreateCard(available[index], Owner));
            available.RemoveAt(index);
        }
        return cards;
    }

    protected static bool IsBasic(CardModel card, CardTag tag) =>
        card.Rarity == CardRarity.Basic && card.Tags.Contains(tag);
}

// Permanent card changes belong to the deck card, and are put back after native
// deserialization applies that card's normal upgrade and enchantment.
[HarmonyPatch(typeof(CardModel), nameof(CardModel.FromSerializable))]
internal static class TwinDeckMarks
{
    private static readonly SavedSpireField<CardModel, bool> Innate = new(() => false, "TwinInnate");
    private static readonly SavedSpireField<CardModel, bool> Free = new(() => false, "TwinFreeSkill");
    private static readonly SavedSpireField<CardModel, int> TuningReduction = new(() => 0, "MochaTuningReduction");
    private static readonly SavedSpireField<CardModel, bool> FreshBoxRetain = new(() => false, "YuzuFreshBoxRetain");
    internal static readonly SavedSpireField<CardModel, int> PairSlot = new(() => 0, "TwinPairSlot");

    internal static void Initialize()
    {
        Innate.CopyOnClone();
        Free.CopyOnClone();
        TuningReduction.CopyOnClone();
        FreshBoxRetain.CopyOnClone();
        _ = PairSlot.Name;
    }

    internal static void MakeInnate(CardModel card)
    {
        Innate[card] = true;
        card.AddKeyword(CardKeyword.Innate);
    }

    internal static void MakeFree(CardModel card)
    {
        Free[card] = true;
        card.EnergyCost.SetCustomBaseCost(0);
    }

    internal static void MarkFreshBox(CardModel card)
    {
        FreshBoxRetain[card] = true;
        card.AddKeyword(CardKeyword.Retain);
    }

    internal static bool HasFreshBox(CardModel card) => FreshBoxRetain[card];

    internal static void ReduceEnergyCost(CardModel card, int amount)
    {
        int reduction = Math.Min(amount, card.EnergyCost.GetWithModifiers(CostModifiers.None));
        TuningReduction[card] += reduction;
        ApplyReduction(card, reduction);
    }

    private static void ApplyReduction(CardModel card, int amount) =>
        card.EnergyCost.SetCustomBaseCost(Math.Max(0, card.EnergyCost.GetWithModifiers(CostModifiers.None) - amount));

    private static void Postfix(CardModel __result)
    {
        if (Innate[__result])
            __result.AddKeyword(CardKeyword.Innate);
        if (FreshBoxRetain[__result])
            __result.AddKeyword(CardKeyword.Retain);
        if (Free[__result])
            __result.EnergyCost.SetCustomBaseCost(0);
        else if (TuningReduction[__result] > 0)
            ApplyReduction(__result, TuningReduction[__result]);
    }
}
