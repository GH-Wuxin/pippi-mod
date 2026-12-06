using System.Reflection.Emit;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Cards;
using MegaCrit.Sts2.Core.Nodes.Multiplayer;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Nodes.Vfx;

namespace Pippi.PippiCode.Character;

// A Power can ask for a choice while its card is still flying to the player.
// That effect owns the view and returns it to the pool when the flight ends.
// If the teammate indicator borrows it too, resuming the choice can move a
// new hand card into the play pile or leave a tween on the next reward card.
[HarmonyPatch(typeof(NMultiplayerPlayerIntentHandler), "BeforeActionPausedForPlayerChoice")]
internal static class PippiMultiplayerCardChoice
{
    private static NCard? FindChoiceView(CardModel card, PileType? pile)
    {
        var view = NCard.FindOnTable(card, pile);
        if (view == null || card.Type != CardType.Power || NCombatRoom.Instance is not { } room ||
            !card.Owner.RunState.Players.Any(player => player.Character is Pippi))
            return view;

        // Returning null here uses the game's own separate teammate preview.
        // The native handler still manages the dots, hover tips and cleanup.
        foreach (var child in room.CombatVfxContainer.GetChildren())
            if (child is NCardFlyPowerVfx flight && flight.CardNode == view)
                return null;
        return view;
    }

    // Change just this lookup. Pile movement, the flight itself and other
    // callers must still be able to find the original card on the table.
    private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
    {
        var code = instructions.ToList();
        var find = AccessTools.Method(typeof(NCard), nameof(NCard.FindOnTable),
            [typeof(CardModel), typeof(PileType?)]);
        if (find == null || code.Count(op => op.Calls(find)) != 1)
        {
            MainFile.Logger.Warn("Teammate card preview lookup changed. Leaving the native handler intact.");
            return code;
        }
        code.Single(op => op.Calls(find)).operand =
            AccessTools.Method(typeof(PippiMultiplayerCardChoice), nameof(FindChoiceView));
        return code;
    }
}
