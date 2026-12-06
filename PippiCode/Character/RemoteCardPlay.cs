using System.Collections;
using System.Reflection;
using System.Runtime.CompilerServices;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Cards;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Runs;
using Pippi.PippiCode.Cards;

namespace Pippi.PippiCode.Character;

// Each peer refreshes a queued card before validating and paying for it.
// A broken preview must not abort that peer's entire PlayCardAction.
internal static class RemoteCardPlay
{
    private static readonly Type? Item = AccessTools.Inner(typeof(NCardPlayQueue), "QueueItem");
    private static readonly FieldInfo? ActionField = Item?.GetField("action");
    private static readonly FieldInfo? CardField = Item?.GetField("card");
    private static readonly MethodInfo? RemoveAt = AccessTools.Method(typeof(NCardPlayQueue),
        "RemoveCardFromQueue", [typeof(int)]);

    private static bool Remote(PlayCardAction action) =>
        action.Player.RunState.Players.Count > 1 && !LocalContext.IsMe(action.Player);

    private static string Key(PlayCardAction play)
    {
        var players = play.Player.RunState.Players;
        int seat = 0;
        for (int i = 0; i < players.Count; i++)
            if (players[i] == play.Player) { seat = i + 1; break; }
        return $"action={play.Id} seat={seat} card={play.CardModelId} index={play.NetCombatCard.CombatCardIndex}";
    }

    // A detached or returned node can already belong to a different hand. Drop
    // just its queue entry. CardPileCmd creates a fresh view on entry to Play.
    [HarmonyPatch(typeof(NCardPlayQueue), nameof(NCardPlayQueue.UpdateCardBeforeExecution))]
    private static class DiscardStalePreview
    {
        private static void Prefix(NCardPlayQueue __instance, PlayCardAction playCardAction, IList ____playQueue)
        {
            if (!Remote(playCardAction) || playCardAction.NetCombatCard.ToCardModelOrNull() is not PippiCard ||
                ActionField == null || CardField == null || RemoveAt == null) return;
            for (int i = 0; i < ____playQueue.Count; i++)
            {
                var item = ____playQueue[i];
                if (!ReferenceEquals(ActionField.GetValue(item), playCardAction)) continue;
                if (CardField.GetValue(item) is NCard node && GodotObject.IsInstanceValid(node) &&
                    !node.IsQueuedForDeletion() && node.GetParent() == __instance) return;
                RemoveAt.Invoke(__instance, [i]);
                MainFile.Logger.Warn("[Pippi sync] Detached remote preview, removed stale entry. " + Key(playCardAction));
                return;
            }
        }
    }

    // This native method only updates the target preview and card appearance.
    // Keep the already bound card on a failed refresh. Never bypass card lookup,
    // targeting, CanPlay, payment, gameplay hooks, or the native checksum.
    [HarmonyPatch(typeof(NCardPlayQueue), "UpdateCardVisuals")]
    private static class RefreshPreview
    {
        private static Exception? Finalizer(Exception? __exception, object __0)
        {
            if (__exception == null) return null;
            if (ActionField?.GetValue(__0) is not PlayCardAction play || play.Player.RunState.Players.Count < 2 ||
                CardField?.GetValue(__0) is not NCard node || !GodotObject.IsInstanceValid(node) ||
                node.Model is not PippiCard { IsMutable: true } card || play.NetCombatCard.ToCardModelOrNull() != card ||
                card.Id != play.CardModelId || card.Owner != play.Player)
                return __exception;

            MainFile.Logger.Warn($"[Pippi sync] Queue preview failed. {Key(play)} remote={Remote(play)}\n{__exception}");
            return null;
        }
    }

    // Record the result of the game's actual checks. Re-running a check for
    // logging can observe a different state or trigger another mod's hooks.
    private sealed class Trace(PlayCardAction play, CardModel? card)
    {
        private readonly int? _energy = play.Player.PlayerCombatState?.Energy;
        private readonly PileType? _pile = card?.Pile?.Type;
        internal bool Matches(CardModel model) => ReferenceEquals(card, model);
        internal string? Rejected;
        internal bool PaymentStarted;
        private bool _canceled;
        internal void Cancel(GameAction _) => _canceled = true;
        internal void Finish(GameAction _)
        {
            play.BeforeCancelled -= Cancel;
            play.JustBeforeFinished -= Finish;
            Traces.Remove(play);
            bool ownerMatch = card is { IsMutable: true } && card.Owner == play.Player;
            bool mismatch = card?.Id != play.CardModelId || !ownerMatch;
            bool failed = mismatch || _canceled || !PaymentStarted || play.Exception != null;
            if (!failed && card is not Burst) return;
            string message = $"[Pippi sync] {Key(play)} resolved={card?.Id} ownerMatch={ownerMatch} " +
                $"pile={_pile?.ToString() ?? "none"}->{card?.Pile?.Type.ToString() ?? "none"} energy={_energy}->{play.Player.PlayerCombatState?.Energy} " +
                $"target={play.TargetId} canceled={_canceled} paymentStarted={PaymentStarted}";
            if (failed)
                MainFile.Logger.Warn($"{message} lastRejectedCheck={Rejected ?? "none"} {play.Exception?.GetBaseException()}");
            else
                MainFile.Logger.Info(message);
        }
    }
    private static readonly ConditionalWeakTable<PlayCardAction, Trace> Traces = new();

    [HarmonyPatch(typeof(PlayCardAction), "ExecuteAction")]
    private static class Observe
    {
        private static void Prefix(PlayCardAction __instance)
        {
            if (__instance.Player.RunState.Players.Count < 2) return;
            var card = __instance.NetCombatCard.ToCardModelOrNull();
            if (card is not PippiCard && !__instance.CardModelId.Entry.StartsWith("PIPPI-", StringComparison.Ordinal)) return;
            var trace = new Trace(__instance, card);
            Traces.Add(__instance, trace);
            __instance.BeforeCancelled += trace.Cancel;
            __instance.JustBeforeFinished += trace.Finish;
        }
    }

    private static Trace? Active(CardModel card) =>
        card is PippiCard { IsMutable: true } && RunManager.Instance?.ActionExecutor?.CurrentlyRunningAction is PlayCardAction play &&
        Traces.TryGetValue(play, out var trace) && trace.Matches(card) ? trace : null;

    [HarmonyPatch(typeof(CardModel), nameof(CardModel.SpendResources))]
    private static class Payment
    {
        private static void Prefix(CardModel __instance)
        {
            if (Active(__instance) is { } trace) trace.PaymentStarted = true;
        }
    }

    [HarmonyPatch]
    private static class Rejection
    {
        private static MethodBase TargetMethod() => AccessTools.Method(typeof(CardModel), nameof(CardModel.CanPlay),
            [typeof(UnplayableReason).MakeByRefType(), typeof(AbstractModel).MakeByRefType()]);
        private static void Postfix(CardModel __instance, bool __result, UnplayableReason __0, AbstractModel? __1)
        {
            if (!__result && Active(__instance) is { PaymentStarted: false } trace)
                trace.Rejected = __1 == null ? __0.ToString() : $"{__0}/{__1.Id}";
        }
    }

    [HarmonyPatch(typeof(CardModel), nameof(CardModel.IsValidTarget))]
    private static class TargetRejection
    {
        private static void Postfix(CardModel __instance, bool __result)
        {
            if (!__result && Active(__instance) is { PaymentStarted: false } trace)
                trace.Rejected = "InvalidTarget";
        }
    }
}
