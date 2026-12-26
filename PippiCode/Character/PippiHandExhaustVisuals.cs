using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.CompilerServices;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Cards;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Vfx.Cards;

namespace Pippi.PippiCode.Character;

/// <summary>
/// Exhaust VFX can outlive the ownership of their pooled visual. Never let an old
/// effect return a reused NCard (including when its new model is the same card).
/// Coalesce pending returns for every card view before a new holder can borrow it.
/// </summary>
internal static class PippiHandExhaustVisuals
{
    private sealed class Lifetime
    {
        internal long Generation;
        internal long LeaseSerial;
        internal bool HasExhaustLease;
        internal bool ReturnPending;
    }

    private sealed record Lease(NCard Card, CardModel Model, Node Parent, long Generation, long Serial);

    private static readonly ConditionalWeakTable<NCard, Lifetime> Lifetimes = new();
    private static readonly ConditionalWeakTable<Control, Lease> Effects = new();
    private static readonly ConditionalWeakTable<CardModel, Node2D> Burning = new();

    // The pile tween runs outside the card's async context. Associate one
    // native hand departure with its stage and clear it even if cancelled.
    internal static async Task<bool> BurnHandCard(PlayerChoiceContext context, CardModel card, Node2D fire)
    {
        Burning.AddOrUpdate(card, fire);
        try { return (await CardCmd.Exhaust(context, card))?.success == true; }
        finally { Burning.Remove(card); }
    }

    private static readonly MethodInfo NativeReturn =
        AccessTools.Method(typeof(GodotTreeExtensions), nameof(GodotTreeExtensions.QueueFreeSafely));
    private static readonly MethodInfo OwnedReturn =
        AccessTools.Method(typeof(PippiHandExhaustVisuals), nameof(ReturnFromEffect));

    [HarmonyPatch(typeof(NCard), nameof(NCard.OnReturnedFromPool))]
    private static class BeginNewLifetime
    {
        private static void Prefix(NCard __instance)
        {
            if (!Lifetimes.TryGetValue(__instance, out var lifetime))
                return;
            lifetime.Generation++;
            lifetime.HasExhaustLease = false;
            lifetime.ReturnPending = false;
        }
    }

    [HarmonyPatch]
    private static class CaptureOwnership
    {
        private static IEnumerable<MethodBase> TargetMethods()
        {
            yield return AccessTools.Method(typeof(NCardExhaustQuickVfx), nameof(NCardExhaustQuickVfx.Create));
            yield return AccessTools.Method(typeof(NCardExhaustVfx), nameof(NCardExhaustVfx.Create));
        }

        private static bool Prefix(NCard cardNode, out Vector2? __state)
        {
            __state = cardNode?.IsInsideTree() == true ? cardNode.GlobalPosition : null;
            if (__state is not { } position || cardNode?.Model is not { } model ||
                !Burning.TryGetValue(model, out var fire) || !GodotObject.IsInstanceValid(fire) ||
                !fire.IsInsideTree() || fire.IsQueuedForDeletion() || !fire.HasMethod("consume")) return true;
            Burning.Remove(model);
            // The native null-effect branch returns the view to the pool.
            // Borrow only the portrait already on screen, never the NCard.
            var texture = cardNode.GetNodeOrNull<TextureRect>("%Portrait")?.Texture;
            return !fire.Call("consume", position, texture is null ? default(Variant) : texture).AsBool();
        }

        private static void Postfix(NCard cardNode, Control? __result, Vector2? __state)
        {
            if (__result == null || cardNode.Model is not { } model || cardNode.GetParent() is not { } parent)
                return;
            var lifetime = Lifetimes.GetValue(cardNode, static _ => new Lifetime());
            if (lifetime.ReturnPending)
                return;
            lifetime.HasExhaustLease = true;
            Effects.AddOrUpdate(__result, new Lease(cardNode, model, parent, lifetime.Generation, ++lifetime.LeaseSerial));
            PippiSkillDisplay.AnimateSelectedExhaust(cardNode, __result);
            SongDeletion.TryShow(model, __result, __state);
        }
    }

    [HarmonyPatch(typeof(GodotTreeExtensions), nameof(GodotTreeExtensions.QueueFreeSafely))]
    private static class QueueCardVisualOnlyOnce
    {
        [HarmonyPriority(Priority.First)]
        private static bool Prefix(Node node)
        {
            if (node is not NCard card || !GodotObject.IsInstanceValid(card))
                return true;
            // Two deferred frees can straddle a new borrow; the second would erase
            // the new holder's portrait. Mark before removal can trigger _ExitTree.
            var lifetime = Lifetimes.GetValue(card, static _ => new Lifetime());
            if (lifetime.ReturnPending)
                return false;
            lifetime.ReturnPending = true;
            return true;
        }
    }

    private static void ReturnFromEffect(Node node, Control effect)
    {
        if (node is not NCard card)
        {
            // Full exhaust also cleans up its own unpooled effect; keep that native.
            node.QueueFreeSafely();
            return;
        }

        if (!GodotObject.IsInstanceValid(card) ||
            !Effects.TryGetValue(effect, out var lease) || !ReferenceEquals(lease.Card, card) ||
            !Lifetimes.TryGetValue(card, out var lifetime) || lifetime.Generation != lease.Generation ||
            !lifetime.HasExhaustLease || lifetime.ReturnPending || lifetime.LeaseSerial != lease.Serial ||
            !ReferenceEquals(card.Model, lease.Model) ||
            !ReferenceEquals(card.GetParent(), lease.Parent) ||
            NPlayerHand.Instance?.IsAncestorOf(card) == true)
            return;

        card.QueueFreeSafely();
    }

    [HarmonyPatch]
    private static class GuardEffectReturns
    {
        private static IEnumerable<MethodBase> TargetMethods()
        {
            foreach (var type in new[] { typeof(NCardExhaustQuickVfx), typeof(NCardExhaustVfx) })
            {
                if (AccessTools.DeclaredMethod(type, "_ExitTree") is { } exit)
                    yield return exit;
                var asyncMethod = AccessTools.DeclaredMethod(type,
                    type == typeof(NCardExhaustQuickVfx) ? nameof(NCardExhaustQuickVfx.PlayAnimation) : "DelayedFree");
                if (asyncMethod != null && AccessTools.AsyncMoveNext(asyncMethod) is { } moveNext)
                    yield return moveNext;
                else
                    MainFile.Logger.Warn($"Exhaust visual lifetime: no deferred release hook found for {type.Name}.");
            }
        }

        private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions, MethodBase original)
        {
            var code = instructions.ToList();
            bool isExit = original.Name == "_ExitTree";
            var owner = isExit ? null : AccessTools.Field(original.DeclaringType, "<>4__this");
            var effectType = isExit ? original.DeclaringType : owner?.FieldType;
            int expectedCalls = !isExit && effectType == typeof(NCardExhaustVfx) ? 2 : 1;
            if (effectType == null || code.Count(op => op.Calls(NativeReturn)) != expectedCalls)
            {
                MainFile.Logger.Warn($"Exhaust visual lifetime: release layout changed in {original.DeclaringType?.Name}.{original.Name}.");
                return code;
            }

            var guarded = new List<CodeInstruction>(code.Count + expectedCalls * 2);
            foreach (var op in code)
            {
                if (!op.Calls(NativeReturn))
                {
                    guarded.Add(op);
                    continue;
                }
                var instance = new CodeInstruction(OpCodes.Ldarg_0);
                instance.labels.AddRange(op.labels);
                instance.blocks.AddRange(op.blocks);
                guarded.Add(instance);
                if (owner != null)
                    guarded.Add(new CodeInstruction(OpCodes.Ldfld, owner));
                guarded.Add(new CodeInstruction(OpCodes.Call, OwnedReturn));
            }
            return guarded;
        }
    }
}
