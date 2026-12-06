using System.Runtime.CompilerServices;
using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Actions;
using MegaCrit.Sts2.Core.Entities.Multiplayer;
using MegaCrit.Sts2.Core.GameActions;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Runs;
using Pippi.PippiCode.Act4;

namespace Pippi.PippiCode.Character;

// !ban can close the play window while a teammate is still choosing a card.
// Keep the native cancellation of queued plays. Extend only the turn-end wait:
// starting hand hooks may still own a choice, even before its enqueue packet
// arrives. Hook IDs are generated in simulation order on every peer.
internal static class PartyTurnChoices
{
    private sealed class Pending
    {
        internal readonly HashSet<GameAction> Actions = [];

        internal void Add(GameAction action)
        {
            if (!Actions.Add(action)) return;
            action.JustBeforeFinished += Remove;
            action.BeforeCancelled += Remove;
        }

        private void Remove(GameAction action)
        {
            action.JustBeforeFinished -= Remove;
            action.BeforeCancelled -= Remove;
            Actions.Remove(action);
        }
    }

    private static readonly ConditionalWeakTable<ICombatState, Pending> ByCombat = new();

    [HarmonyPatch(typeof(ActionQueueSynchronizer), nameof(ActionQueueSynchronizer.GenerateHookAction))]
    private static class TrackChoice
    {
        private static void Postfix(GenericHookGameAction __result)
        {
            if (__result.ActionType is not (GameActionType.CombatPlayPhaseOnly or GameActionType.Combat) ||
                CombatManager.Instance.DebugOnlyGetState() is not { } combat || combat.Players.Count < 2 ||
                combat.Encounter is not PpyEncounter)
                return;
            ByCombat.GetOrCreateValue(combat).Add(__result);
        }
    }

    // PopAction notifies the original wait after the final continuation has
    // finished and the action checksum has been taken. A second choice in the
    // same hook must not release the wait after the first selection.
    [HarmonyPatch(typeof(ActionQueueSet), nameof(ActionQueueSet.AreAnyPlayerDrivenActionsBeingExecuted))]
    private static class WaitAtTurnEnd
    {
        private static void Postfix(ActionQueueSet __instance, bool excludeEndOfTurn, ref bool __result)
        {
            if (__result || excludeEndOfTurn ||
                CombatManager.Instance.DebugOnlyGetState() is not { } combat ||
                !ByCombat.TryGetValue(combat, out var pending) || pending.Actions.Count == 0)
                return;
            var manager = RunManager.Instance;
            if (manager.ActionQueueSet == __instance &&
                manager.ActionQueueSynchronizer.CombatState == ActionSynchronizerCombatState.EndTurnPhaseOne)
                __result = true;
        }
    }
}
