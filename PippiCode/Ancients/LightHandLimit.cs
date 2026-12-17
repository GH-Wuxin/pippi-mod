using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using Pippi.PippiCode.Character;

namespace Pippi.PippiCode.Ancients;

// The engine exposes a global hand limit, but two players in the same turn can
// have different caps. Change only the destination checks, never the global value.
[HarmonyPatch]
internal static class LightHandLimit
{
    internal static bool Enabled(Player? player) => player?.Character is Character.Pippi && LightMode.For(player);
    internal static int For(Player player) => Limit(CardPile.MaxCardsInHand, player);

    private static int Limit(int standard, Player? player)
    {
        if (player is null || !Enabled(player)) return standard;
        int limit = player.GetRelic<EmptyPlatter>() is { IsMelted: false } ? Math.Min(5, standard) : standard;
        if (player.GetRelic<MechanicalKeyboard>() is { IsMelted: false })
            limit += player.Deck.Cards.Count / 15;
        if (player.GetRelic<SevenKey>() is { IsMelted: false } && player.PlayerCombatState?.TurnNumber <= 3)
            limit = Math.Min(7, limit);
        return limit;
    }

    // The native bulk add checks each card independently. Once the hand has an
    // incumbent, retrieve its actual owner (gifts can be sent across seats).
    private static int Destination(int standard, CardPile hand) => Limit(standard, hand.Cards.FirstOrDefault()?.Owner);

    private static IEnumerable<MethodBase> TargetMethods()
    {
        yield return AccessTools.AsyncMoveNext(AccessTools.DeclaredMethod(typeof(MegaCrit.Sts2.Core.Combat.CombatManager), "SetupPlayerTurn"));
        yield return AccessTools.AsyncMoveNext(AccessTools.DeclaredMethod(typeof(CardPileCmd), "DrawInternal"));
        yield return AccessTools.AsyncMoveNext(AccessTools.GetDeclaredMethods(typeof(CardPileCmd))
            .Single(m => m.Name == nameof(CardPileCmd.Add) && m.GetParameters().Length == 6 &&
                m.GetParameters()[1].ParameterType == typeof(CardPile)));
        yield return AccessTools.DeclaredMethod(typeof(CardPileCmd), "CheckIfDrawIsPossibleAndShowThoughtBubbleIfNot");
    }

    private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions, MethodBase original)
    {
        var getter = AccessTools.PropertyGetter(typeof(CardPile), nameof(CardPile.MaxCardsInHand));
        var arg = original.IsStatic ? null : AccessTools.GetDeclaredFields(original.DeclaringType)
            .Single(f => f.Name == "newPile" && f.FieldType == typeof(CardPile) ||
                         f.Name == "player" && f.FieldType == typeof(Player));
        var resolve = AccessTools.DeclaredMethod(typeof(LightHandLimit),
            arg?.FieldType == typeof(CardPile) ? nameof(Destination) : nameof(Limit));
        foreach (var instruction in instructions)
        {
            yield return instruction;
            if (!instruction.Calls(getter)) continue;
            yield return new CodeInstruction(OpCodes.Ldarg_0);
            if (arg is not null) yield return new CodeInstruction(OpCodes.Ldfld, arg);
            yield return new CodeInstruction(OpCodes.Call, resolve);
        }
    }
}
