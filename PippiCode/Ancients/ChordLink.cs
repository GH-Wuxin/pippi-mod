using System.Reflection;
using BaseLib.Abstracts;
using HarmonyLib;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Runs;

namespace Pippi.PippiCode.Ancients;

// The number is the exact pair slot, not the number of independent copies.
public sealed class ChordLink : CustomEnchantmentModel
{
    protected override string CustomIconPath => MainFile.ResPath + "/images/relics/chord.png";
    public override bool ShowAmount => true;

    internal static bool CanBind(CardModel card) => card.Enchantment is null &&
        ModelDb.Enchantment<ChordLink>().CanEnchant(card);
    internal static int Slot(CardModel card) => card.Enchantment is ChordLink { Amount: 1 or 2 } link
        ? link.Amount : TwinDeckMarks.PairSlot[card];

    [HarmonyPatch(typeof(RunState), nameof(RunState.FromSerializable))]
    private static class MigrateLegacy
    {
        private static void Postfix(RunState __result)
        {
            foreach (var owner in __result.Players)
            {
                if (!LightHandLimit.Enabled(owner) || owner.GetRelic<Chord>() is not { IsMelted: false })
                    continue;
                foreach (var card in owner.Deck.Cards)
                {
                    int slot = TwinDeckMarks.PairSlot[card];
                    if (slot is not (1 or 2) || !CanBind(card)) continue;

                    // Use native load semantics; do not append a fresh enchantment
                    // event to the saved historical map when migrating its deck.
                    var enchantment = ModelDb.Enchantment<ChordLink>().ToMutable();
                    card.EnchantInternal(enchantment, slot);
                    enchantment.ModifyCard();
                    card.FinalizeUpgradeInternal();
                    TwinDeckMarks.PairSlot[card] = 0;
                }
            }
        }
    }

    [HarmonyPatch]
    private static class NonPairCopies
    {
        private static IEnumerable<MethodBase> TargetMethods()
        {
            yield return AccessTools.Method(typeof(RunState), nameof(RunState.CloneCard));
            yield return AccessTools.Method(typeof(CardModel), nameof(CardModel.CreateClone));
        }

        private static void Postfix(CardModel __result)
        {
            // Duplicating a card isn't selecting a third member of the pair.
            if (__result.Enchantment is ChordLink) CardCmd.ClearEnchantment(__result);
        }
    }

    [HarmonyPatch(typeof(CardPileCmd), nameof(CardPileCmd.AddGeneratedCardsToCombat))]
    private static class GeneratedCopies
    {
        private static void Prefix(ref IEnumerable<CardModel> __0)
        {
            // Direct copies such as osu!direct go through CombatState.CloneCard
            // just like the original combat-deck copy. Distinguish them when
            // they are actually inserted through the native generation API.
            var cards = __0 as IReadOnlyCollection<CardModel> ?? __0.ToArray();
            foreach (var card in cards)
                if (card.Pile is null && card.Enchantment is ChordLink)
                    CardCmd.ClearEnchantment(card);
            __0 = cards;
        }
    }
}
