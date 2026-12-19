using System.Collections;
using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.CompilerServices;
using BaseLib.Utils;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Commands.Builders;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Cards;
using MegaCrit.Sts2.Core.Nodes.Vfx;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Saves;
using MegaCrit.Sts2.Core.Settings;
using Pippi.PippiCode.Cards;
using Pippi.PippiCode.Monsters;
using Pippi.PippiCode.Act4;
using Pippi.PippiCode.Settings;

namespace Pippi.PippiCode.Character;

// Lobby transport only. The saved preference lives on the run, with no extra HUD modifier.
public sealed class NormalPartyPresentation : ModifierModel { }

internal static class FastPresentation
{
    private static SavedSpireField<IRunState, bool>? normalParty;
    internal static void Initialize() => normalParty = new(() => false, "NormalPartyPresentationV1");
    internal static void Start(IRunState run, bool normal)
    {
        if (normalParty != null) normalParty[run] = normal;
    }
    internal static bool Enabled(IRunState run) => run.Players.Count > 1
        ? !(normalParty?[run] ?? false) : PippiAudioSettings.FastSolo;

    // A scope follows the card's asynchronous continuations, including automatic
    // plays. Do not change the engine clock, choice tasks or the action executor.
    private sealed class Play(CardModel card, int waiting, bool child)
    {
        internal readonly CardModel Card = card;
        internal readonly bool Child = child;
        internal readonly float Scale = (waiting switch { >= 7 => .46f, >= 4 => .63f, >= 2 => .8f, _ => 1f })
            * (child ? .77f : 1f);
        internal int Hits = 1;
        internal int Impacts;
        internal int StatusCount;
        internal float MotionRate => Math.Min(2.25f, 1.65f / Scale);
        internal float Beat => Hits switch
        {
            <= 1 => .18f,
            <= 3 => .33f / Hits,
            <= 6 => .47f / Hits,
            <= 12 => .65f / Hits,
            _ => .86f / Hits
        };
    }
    private static readonly AsyncLocal<Play?> Current = new();
    private static readonly FieldInfo? Queues = AccessTools.Field(typeof(ActionQueueSet), "_actionQueues");
    private static readonly FieldInfo? Actions = AccessTools.Inner(typeof(ActionQueueSet), "ActionQueue")?.GetField("actions");
    private static int Waiting()
    {
        if (RunManager.Instance.ActionQueueSet is not { } set || Queues?.GetValue(set) is not IEnumerable queues) return 0;
        int count = 0;
        foreach (object queue in queues)
            if (Actions?.GetValue(queue) is IEnumerable<GameAction> actions)
                count += actions.Count(a => a is PlayCardAction && a != RunManager.Instance.ActionExecutor.CurrentlyRunningAction);
        return count;
    }

    private static float MotionRate => Current.Value?.MotionRate ?? SaveManager.Instance.PrefsSave.FastMode switch
    {
        FastModeType.Instant => 2.25f,
        FastModeType.Fast => 1.55f,
        _ => 1f
    };

    internal static void Pace(Node node) => node.SetMeta("pippi_motion_rate", MotionRate);
    internal static float OopartSpacing => Current.Value is { } play ? .065f * play.Scale : 0;
    internal static Task Windup(float fast, float normal) => Current.Value is { } play
        ? Short(fast, normal, .11f * play.Scale, false, default) : Cmd.CustomScaledWait(fast, normal);

    [HarmonyPatch(typeof(CardModel), nameof(CardModel.OnPlayWrapper))]
    private static class Scope
    {
        private static void Prefix(CardModel __instance, bool isAutoPlay, out Play? __state)
        {
            __state = Current.Value;
            var run = __instance.Owner.RunState;
            Current.Value = Enabled(run) && (__instance is PippiCard || run.Players.Any(p => p.Character is Pippi))
                ? new Play(__instance, Waiting(), isAutoPlay || __state != null) : null;
            if (__instance.Owner.Character is Pippi && __instance.Owner.Creature.GetCreatureNode()?.Body is Node rig)
                Pace(rig);
        }

        // The async wrapper has captured its context before returning its Task.
        private static void Finalizer(Play? __state) => Current.Value = __state;
    }

    // AutoPlay can move a generated card into play before entering OnPlayWrapper.
    // Include that first flight in the same pacing policy.
    [HarmonyPatch(typeof(CardCmd), nameof(CardCmd.AutoPlay))]
    private static class AutoScope
    {
        private static void Prefix(CardModel card, out Play? __state)
        {
            __state = Current.Value;
            var run = card.Owner.RunState;
            if (Enabled(run) && (card is PippiCard || run.Players.Any(p => p.Character is Pippi)))
                Current.Value = new Play(card, Waiting(), true);
        }
        private static void Finalizer(Play? __state) => Current.Value = __state;
    }

    [HarmonyPatch(typeof(AttackCommand), nameof(AttackCommand.Execute))]
    private static class HitCount
    {
        private static void Prefix(AttackCommand __instance, int ____hitCount, bool ____playOnEveryHit,
            bool ____shouldPlayAnimation, float[] ____waitBeforeHit, ref float ____attackerAnimDelay)
        {
            var play = Current.Value;
            if (play != null) play.Hits = Math.Max(1, ____hitCount);
            if (!____shouldPlayAnimation || __instance.Attacker?.Player?.Character is not Pippi ||
                ____waitBeforeHit.Any(t => t > 0)) return;
            PippiSignatureAttack.Schedule(__instance, ____hitCount, ____playOnEveryHit, MotionRate,
                play == null ? null : Math.Min(.088f, play.Beat * .58f) * play.Scale, ref ____attackerAnimDelay);
        }
    }

    // Replace only presentation waits at their native call sites. Other Cmd waits
    // (including decisions, boss transitions and room scripts) retain their timing.
    [HarmonyPatch]
    private static class Intervals
    {
        private static readonly Dictionary<MethodBase, string> Roles = [];
        private static IEnumerable<MethodBase> TargetMethods()
        {
            Roles.Clear();
            void Register(Type owner, string name, string role)
            {
                foreach (var method in AccessTools.GetDeclaredMethods(owner).Where(m => m.Name == name &&
                    !m.IsGenericMethod && m.GetCustomAttribute<AsyncStateMachineAttribute>() != null))
                    Roles[AccessTools.AsyncMoveNext(method)] = role;
            }
            Register(typeof(CardModel), nameof(CardModel.OnPlayWrapper), "card");
            Register(typeof(CardModel), "PlayPowerCardFlyVfx", "power");
            Register(typeof(NCard), nameof(NCard.AnimMultiCardPlay), "repeat");
            Register(typeof(AttackCommand), "ExecuteInternal", "lead");
            Register(typeof(CreatureCmd), nameof(CreatureCmd.TriggerAnim), "lead");
            Register(typeof(CreatureCmd), nameof(CreatureCmd.Damage), "impact");
            Register(typeof(CreatureCmd), nameof(CreatureCmd.GainBlock), "block");
            Register(typeof(CreatureCmd), nameof(CreatureCmd.Heal), "block");
            Register(typeof(PowerCmd), nameof(PowerCmd.Apply), "status");
            Register(typeof(PowerCmd), nameof(PowerCmd.ModifyAmount), "status");
            Register(typeof(PowerCmd), nameof(PowerCmd.Remove), "status");
            Register(typeof(CardPileCmd), nameof(CardPileCmd.Shuffle), "shuffle");
            return Roles.Keys;
        }

        private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions, MethodBase original)
        {
            int index = 0;
            // Use the dealer of this specific damage command. Reflections and
            // other actors still get their own timing and native text layout.
            var dealer = Roles[original] == "impact" ? original.DeclaringType?.GetField("dealer",
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic) : null;
            if (dealer?.FieldType != typeof(Creature)) dealer = null;
            foreach (var op in instructions)
            {
                if (dealer != null && op.opcode == OpCodes.Call && op.operand is MethodInfo { Name: "Create" } create &&
                    (create.DeclaringType == typeof(NDamageNumVfx) || create.DeclaringType == typeof(NDamageBlockedVfx)) &&
                    create.ReturnType == create.DeclaringType)
                {
                    // Leave the original effect on the stack for the engine.
                    yield return op;
                    yield return new CodeInstruction(OpCodes.Dup);
                    yield return new CodeInstruction(OpCodes.Ldarg_0);
                    yield return new CodeInstruction(OpCodes.Ldfld, dealer);
                    yield return new CodeInstruction(OpCodes.Call, AccessTools.Method(typeof(FastPresentation), nameof(PlaceHit)));
                    continue;
                }
                if (op.operand is MethodInfo m && m.DeclaringType == typeof(Cmd) && m.Name == nameof(Cmd.CustomScaledWait))
                {
                    string role = Roles[original];
                    if (role == "card" && index++ == 1) role = "tail";
                    if (dealer != null)
                    {
                        yield return new CodeInstruction(OpCodes.Ldarg_0).MoveLabelsFrom(op);
                        yield return new CodeInstruction(OpCodes.Ldfld, dealer);
                        op.operand = AccessTools.Method(typeof(FastPresentation), nameof(DamageInterval));
                        yield return op;
                        continue;
                    }
                    yield return new CodeInstruction(OpCodes.Ldstr, role).MoveLabelsFrom(op);
                    op.operand = AccessTools.Method(typeof(FastPresentation), nameof(Interval));
                }
                yield return op;
            }
        }
    }

    private static Task Short(float fast, float normal, float cap, bool end, CancellationToken token) =>
        Cmd.CustomScaledWait(Math.Min(fast, cap), Math.Min(normal, cap), end, token);

    private static bool Rapid(Creature? dealer) => dealer?.Monster is
        RhythmMonster { InSequence:true } or DrumBeast { InSequence:true };

    private static void PlaceHit(Node2D? effect, Creature? dealer)
    {
        if (effect != null && dealer?.Monster is Ppy { InSeries:true } &&
            dealer.GetCreatureNode()?.Visuals?.GetNodeOrNull<Node2D>("%Visuals/PpyPerformance") is {} performance)
            performance.Call("spread_hit",effect,effect is NDamageBlockedVfx);
        if (effect != null && Rapid(dealer) && dealer!.GetCreatureNode()?.Visuals?.GetNodeOrNull<Node2D>("%Visuals") is {} stage &&
            stage.HasMethod("spread_hit"))
            stage.Call("spread_hit", effect, effect is NDamageBlockedVfx);
    }

    private static Task DamageInterval(float fast, float normal, bool end, CancellationToken token, Creature? dealer)
    {
        if (dealer?.Monster is Ppy { InSeries:true } ppy)
        {
            float beat=ppy.Phase switch { 1=>.075f,3=>.060f,_=>.083f };
            return Cmd.CustomScaledWait(beat*.72f,beat,end,token);
        }
        if (Rapid(dealer))
            return token.IsCancellationRequested ? Task.FromCanceled(token) : Task.CompletedTask;
        return Interval(fast, normal, end, token, "impact");
    }

    private static Task Interval(float fast, float normal, bool end, CancellationToken token, string role)
    {
        if (Current.Value is not { } p) return Cmd.CustomScaledWait(fast, normal, end, token);
        float cap = role switch
        {
            "card" => p.Child ? .042f : .07f,
            "tail" => 0,
            "power" => .09f,
            "repeat" => .085f,
            "lead" => p.Impacts == 0 ? Math.Min(.088f, p.Beat * .58f) : p.Beat * .24f,
            "impact" => p.Impacts++ == 0 ? p.Beat * .32f : p.Beat * (p.Hits >= 13 ? .84f : .72f),
            "block" => .058f,
            "shuffle" => .08f,
            "status" when p.Card is Ooparts => .075f / Math.Max(1, p.Card.CombatState?.HittableEnemies.Count ?? 1),
            "status" => p.StatusCount++ == 0 ? .047f : .016f,
            _ => normal
        };
        return Short(fast, normal, cap * p.Scale, end, token);
    }

    // Keep the native completion callbacks. Cards must reach their final pile
    // before the next action uses their node, especially on automatic replays.
    [HarmonyPatch]
    private static class PileMotion
    {
        private static MethodBase TargetMethod() => AccessTools.GetDeclaredMethods(typeof(CardPileCmd))
            .Single(m => m.Name == "GetTweenForCardsChangingPiles" && m.ReturnType == typeof(Tween));
        private static void Postfix(Tween? __result) => Speed(__result);
    }

    [HarmonyPatch(typeof(NCard), nameof(NCard.PlayPileTween), MethodType.Setter)]
    private static class PlayMotion
    {
        private static void Prefix(Tween? __0) => Speed(__0);
    }

    private static void Speed(Tween? tween)
    {
        if (Current.Value is { } p && GodotObject.IsInstanceValid(tween) && tween!.IsValid())
            tween.SetSpeedScale(Math.Min(7f, (p.Child ? 4.9f : 3.3f) / p.Scale));
    }
}
