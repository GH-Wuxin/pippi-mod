using BaseLib.Utils;
using HarmonyLib;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Cards;
using MegaCrit.Sts2.Core.Models.Relics;

namespace Pippi.PippiCode.Act4;

internal static class PurifiedGifts
{
    private static readonly SavedSpireField<Player, string> Picked = new(() => "", "PippiAct4PurifiedGift");

    internal static void Initialize() => _ = Picked.Name;

    internal static IReadOnlyList<RelicModel> Candidates(bool loud) => loud
        ? [ModelDb.Relic<BlessedAntler>(), ModelDb.Relic<BrilliantScarf>(), ModelDb.Relic<DelicateFrond>(),
            ModelDb.Relic<DiamondDiadem>(), ModelDb.Relic<Glitter>(), ModelDb.Relic<JewelryBox>(),
            ModelDb.Relic<LoomingFruit>(), ModelDb.Relic<SignetRing>(), ModelDb.Relic<BeautifulBracelet>()]
        : [ModelDb.Relic<BloodSoakedRose>(), ModelDb.Relic<WhisperingEarring>(), ModelDb.Relic<Fiddle>(),
            ModelDb.Relic<PreservedFog>(), ModelDb.Relic<SereTalon>(), ModelDb.Relic<DistinguishedCape>(),
            ModelDb.Relic<ChoicesParadox>(), ModelDb.Relic<MusicBox>(), ModelDb.Relic<LordsParasol>(),
            ModelDb.Relic<JeweledMask>()];

    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<RelicModel, object> Offers = new();
    private static bool HasPenalty(RelicModel gift) =>
        gift is BlessedAntler or BloodSoakedRose or WhisperingEarring or Fiddle or PreservedFog or SereTalon or DistinguishedCape;

    internal static RelicModel Preview(RelicModel model)
    {
        var offer = model.ToMutable();
        if (HasPenalty(offer)) Offers.Add(offer, new object());
        return offer;
    }

    internal static void Mark(Player owner, RelicModel gift)
    {
        Offers.Remove(gift);
        if (HasPenalty(gift))
            Picked[owner] = gift.Id.Entry;
    }

    private static bool Clean(RelicModel relic) =>
        relic.IsMutable && relic.Owner is { } owner && Picked[owner] == relic.Id.Entry;

    [HarmonyPatch(typeof(RelicModel), "Description", MethodType.Getter)]
    private static class Text
    {
        private static void Postfix(RelicModel __instance, ref LocString __result)
        {
            if (__instance is BanchoGift gift)
                __result = gift.Describe();
            else if (Offers.TryGetValue(__instance, out _) || Clean(__instance))
                __result = new LocString("relics", "PIPPI_ACT4_PURE." + __instance.Id.Entry);
        }
    }

    [HarmonyPatch(typeof(BlessedAntler), nameof(BlessedAntler.BeforeHandDraw))]
    private static class Antler
    {
        private static bool Prefix(BlessedAntler __instance, ref Task __result)
        {
            if (!Clean(__instance))
                return true;
            __result = Task.CompletedTask;
            return false;
        }
    }

    [HarmonyPatch(typeof(BloodSoakedRose), nameof(BloodSoakedRose.AfterObtained))]
    private static class Rose
    {
        private static bool Prefix(BloodSoakedRose __instance, ref Task __result)
        {
            if (!Clean(__instance))
                return true;
            __result = Task.CompletedTask;
            return false;
        }
    }

    [HarmonyPatch(typeof(WhisperingEarring), nameof(WhisperingEarring.AfterAutoPrePlayPhaseEnteredLate))]
    private static class Earring
    {
        private static bool Prefix(WhisperingEarring __instance, ref Task __result)
        {
            if (!Clean(__instance))
                return true;
            __result = Task.CompletedTask;
            return false;
        }
    }

    [HarmonyPatch(typeof(Fiddle), nameof(Fiddle.ShouldDraw))]
    private static class FiddleDraw
    {
        private static bool Prefix(Fiddle __instance, ref bool __result)
        {
            if (!Clean(__instance))
                return true;
            __result = true;
            return false;
        }
    }

    [HarmonyPatch(typeof(PreservedFog), nameof(PreservedFog.AfterObtained))]
    private static class Fog
    {
        private static bool Prefix(PreservedFog __instance, ref Task __result)
        {
            if (!Clean(__instance))
                return true;
            __result = RemoveCards(__instance);
            return false;
        }

        private static async Task RemoveCards(PreservedFog gift)
        {
            int count = Math.Min(gift.DynamicVars.Cards.IntValue, gift.Owner.Deck.Cards.Count(card => card.IsRemovable));
            if (count == 0)
                return;
            var cards = (await CardSelectCmd.FromDeckForRemoval(gift.Owner,
                new CardSelectorPrefs(CardSelectorPrefs.RemoveSelectionPrompt, count))).ToArray();
            if (cards.Length > 0)
                await CardPileCmd.RemoveFromDeck(cards);
        }
    }

    [HarmonyPatch(typeof(SereTalon), nameof(SereTalon.AfterObtained))]
    private static class Talon
    {
        private static bool Prefix(SereTalon __instance, ref Task __result)
        {
            if (!Clean(__instance))
                return true;
            __result = AddCards<Wish>(__instance.Owner, __instance.DynamicVars["Wishes"].IntValue);
            return false;
        }
    }

    [HarmonyPatch(typeof(DistinguishedCape), nameof(DistinguishedCape.AfterObtained))]
    private static class Cape
    {
        private static bool Prefix(DistinguishedCape __instance, ref Task __result)
        {
            if (!Clean(__instance))
                return true;
            __result = AddCards<Apparition>(__instance.Owner, __instance.DynamicVars.Cards.IntValue);
            return false;
        }
    }

    private static async Task AddCards<T>(Player player, int count) where T : CardModel
    {
        var cards = Enumerable.Range(0, count).Select(_ => player.RunState.CreateCard<T>(player)).ToArray();
        CardCmd.PreviewCardPileAdd(await CardPileCmd.Add(cards, PileType.Deck), 2f);
    }
}
