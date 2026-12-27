using BaseLib.Utils;
using HarmonyLib;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Random;
using MegaCrit.Sts2.Core.ValueProps;
using Pippi.PippiCode.Character;
using Pippi.PippiCode.Powers;
using Pippi.PippiCode.Relics;
using PippiCharacter = Pippi.PippiCode.Character.Pippi;

namespace Pippi.PippiCode.Ancients;

public abstract class TwinRelic : PippiRelic
{
    public override RelicRarity Rarity => RelicRarity.Ancient;
    protected bool Light => LightMode.For(Owner);
    protected bool Revised => IsMutable && LightHandLimit.Enabled(Owner);
    protected int Turn => Owner.PlayerCombatState?.TurnNumber ?? 0;

    protected CardSelectorPrefs Choose(int min, int max) =>
        new(SelectionScreenPrompt, min, max) { Cancelable = min == 0, RequireManualConfirmation = true };

    protected Task GainBpm(PlayerChoiceContext context, int amount) =>
        Owner.Character is PippiCharacter && Owner.Creature.HasPower<BpmPower>()
            ? PowerCmd.Apply<BpmPower>(context, Owner.Creature, amount, Owner.Creature, null)
            : Task.CompletedTask;

    protected Task GainCombo(PlayerChoiceContext context, int amount, CardModel card) =>
        Owner.Character is PippiCharacter && Owner.Creature.GetPower<ComboPower>() is { } combo
            ? combo.GainCombo(context, amount, card)
            : Task.CompletedTask;

    protected Task LoseHp(int amount) =>
        CreatureCmd.Damage(new ThrowingPlayerChoiceContext(), Owner.Creature, amount, ValueProp.Unpowered, null, null);

    protected static IEnumerable<CardModel> GiftCards(Player player, CardType type) =>
        player.Character.CardPool.GetUnlockedCards(player.UnlockState, player.RunState.CardMultiplayerConstraint)
            .Where(card => card.Type == type && card.Rarity is CardRarity.Common or CardRarity.Uncommon or CardRarity.Rare);

    protected List<CardModel> RollCards(Rng rng, IEnumerable<CardModel> pool, int count)
    {
        var available = pool.OrderBy(card => card.Id.Entry, StringComparer.Ordinal).ToList();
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

// RelicOption sets the recipient before building the preview. Use the same owner
// for the offer and the acquired relic, including when inspecting a teammate.
[HarmonyPatch(typeof(RelicModel), "Description", MethodType.Getter)]
internal static class TwinGiftText
{
    private static void Postfix(RelicModel __instance, ref LocString __result)
    {
        if (__instance is not (TwinRelic or MochaRelic or YuzuRelic) || __instance is Act4.BanchoGift ||
            !__instance.IsMutable || __instance.Owner is not { } owner || owner.Character is PippiCharacter)
            return;

        bool light = LightMode.For(owner);
        if (light || __instance is JudgmentLine or PracticeTicket)
            __result = new LocString("relics", __instance.Id.Entry + (light ? ".description.other.light" : ".description.other"));
    }
}

// Permanent card changes belong to the deck card, and are put back after native
// deserialization applies that card's normal upgrade and enchantment.
[HarmonyPatch(typeof(CardModel), nameof(CardModel.FromSerializable))]
internal static class TwinDeckMarks
{
    private static readonly SavedSpireField<CardModel, bool> Innate = new(() => false, "TwinInnate");
    private static readonly SavedSpireField<CardModel, bool> Missing = new(() => false, "TwinMissingKeys");
    private static readonly SavedSpireField<CardModel, bool> Free = new(() => false, "TwinFreeSkill");
    private static readonly SavedSpireField<CardModel, int> TuningReduction = new(() => 0, "MochaTuningReduction");
    private static readonly SavedSpireField<CardModel, bool> FreshBoxRetain = new(() => false, "YuzuFreshBoxRetain");
    internal static readonly SavedSpireField<CardModel, int> PairSlot = new(() => 0, "TwinPairSlot");

    private static readonly SavedSpireField<CardModel, bool> MapTag = new(() => false, "MochaScoreSwap");
    private static readonly SavedSpireField<CardModel, bool> Replay = new(() => false, "MochaReplay");

    internal static bool IsChart(CardModel card) => card.IsMutable && MapTag[card];
    internal static void MakeChart(CardModel card)
    {
        MapTag[card] = true;
        card.AddKeyword(Cards.BeatmapCard.Beatmap);
    }

    internal static void AddReplay(CardModel card)
    {
        Replay[card] = true;
        card.BaseReplayCount++;
    }

    internal static void Initialize()
    {
        MapTag.CopyOnClone();
        Replay.CopyOnClone();
        Innate.CopyOnClone();
        Free.CopyOnClone();
        Missing.CopyOnClone();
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

    internal static void MakeMissingKey(CardModel card)
    {
        MakeFree(card);
        Missing[card] = true;
        card.AddKeyword(CardKeyword.Exhaust);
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
        if (MapTag[__result]) __result.AddKeyword(Cards.BeatmapCard.Beatmap);
        if (Replay[__result]) __result.BaseReplayCount++;
        if (Innate[__result])
            __result.AddKeyword(CardKeyword.Innate);
        if (FreshBoxRetain[__result])
            __result.AddKeyword(CardKeyword.Retain);
        if (Missing[__result])
            __result.AddKeyword(CardKeyword.Exhaust);
        if (Free[__result])
            __result.EnergyCost.SetCustomBaseCost(0);
        else if (TuningReduction[__result] > 0)
            ApplyReduction(__result, TuningReduction[__result]);
    }
}
