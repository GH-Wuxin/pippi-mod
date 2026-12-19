using System.Reflection;
using System.Runtime.CompilerServices;
using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using Pippi.PippiCode.Powers;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Monsters;
using MegaCrit.Sts2.Core.ValueProps;

namespace Pippi.PippiCode.Difficulty;

internal static class HiddenCombat
{
    internal const int PlayLimit = 6;
    private sealed class TurnPlays
    {
        internal int Turn = -1;
        internal int Count;
    }

    private sealed class GrantedRounds
    {
        internal int LastRound;
    }

    private static readonly ConditionalWeakTable<PlayerCombatState, TurnPlays> Plays = new();
    private static readonly ConditionalWeakTable<ICombatState, GrantedRounds> Grants = new();
    private static readonly MethodInfo? SubjectRespawns = AccessTools.PropertyGetter(typeof(TestSubject), "Respawns");

    internal static bool IsThirdForm(Creature creature) =>
        creature.Monster is TestSubject subject && SubjectRespawns?.Invoke(subject, null) is int count && count >= 2;

    // A separate virtual layer never changes Creature.Block; native erosion/reset remains untouched.
    private sealed class Layer
    {
        internal int Size;
        internal int Remaining;
        internal int Round;
        internal bool ThirdForm;
        internal bool Whitecar;
        internal int LayerIndex;
    }

    private sealed class HitScope
    {
        internal readonly Dictionary<Creature, Layer> Broken = new();
    }

    private static readonly ConditionalWeakTable<Creature, Layer> Layers = new();
    private static readonly AsyncLocal<HitScope?> CurrentHit = new();
    private static volatile bool bindingsInstalled;
    private static volatile bool openingBound;
    internal static bool Available => bindingsInstalled && openingBound;

    internal static bool IsExempt(Creature creature) => creature.Monster is (SkulkingColony or Exoskeleton) &&
        !PippiChallengeModes.Whitecar(creature.CombatState?.RunState);
    internal static int VisibleLayer(Creature creature) => CurrentLayer(creature)?.Remaining ?? 0;

    private static Layer? CurrentLayer(Creature target) =>
        Available && Layers.TryGetValue(target, out var layer) && target.CombatState?.RoundNumber == layer.Round &&
        layer.ThirdForm == IsThirdForm(target) ? layer : null;

    internal readonly record struct BlockStrip(long Removed, bool BrokeHidden);

    internal static long StripBudget(Creature target, int percent) =>
        ((long)target.Block + VisibleLayer(target)) * Math.Clamp(percent, 0, 100) / 100;

    // One strip snapshots the displayed defense and spends it in the same order as damage:
    // native Block first, followed by the current HD layer. Any freshly promoted layer
    // belongs to the next action, including the card's separate follow-up attack.
    internal static async Task<BlockStrip> StripBlock(PlayerChoiceContext context, Creature target, int percent, Creature remover)
    {
        var layer = CurrentLayer(target);
        int generation = layer?.LayerIndex ?? -1;
        int nativeBefore = target.Block;
        long budget = StripBudget(target, percent);
        if (budget <= 0) return default;

        int nativeBudget = (int)Math.Min(nativeBefore, budget);
        int hiddenBudget = (int)(budget - nativeBudget);
        long removed = 0;
        if (nativeBudget > 0)
        {
            await CreatureCmd.LoseBlock(context, target, nativeBudget, remover);
            removed = Math.Max(0, nativeBefore - target.Block);
        }

        // Native loss can await block-break listeners. Do not spend a new layer if a
        // listener broke the old one or changed the enemy's combat round/phase.
        if (hiddenBudget == 0 || !target.IsAlive || layer == null || !ReferenceEquals(CurrentLayer(target), layer) ||
            layer.LayerIndex != generation)
            return new(removed, false);

        int spent = Math.Min(hiddenBudget, layer.Remaining);
        if (spent == 0) return new(removed, false);
        layer.Remaining -= spent;
        bool broke = layer.Remaining == 0;
        if (broke)
            PromoteBrokenLayer(target, layer);
        else
            Refresh(target);
        return new(removed + spent, broke);
    }

    private static void Refresh(Creature creature) => HiddenBlockHud.Refresh(creature);

    internal static void InvalidateLayer(Creature creature)
    {
        if (Layers.Remove(creature))
            Refresh(creature);
    }

    internal static void Install()
    {
        var harmony = new Harmony(MainFile.ModId + ".HD");
        try
        {
            const BindingFlags instance = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;
            const string name = nameof(Creature.DamageBlockInternal);
            var block = typeof(Creature).GetMethod(name, instance, [typeof(decimal), typeof(ValueProp), typeof(bool)]);
            var postfix = nameof(AfterDamageBlock);
            if (block is null)
            {
                block = typeof(Creature).GetMethod(name, instance, [typeof(decimal), typeof(ValueProp)]);
                postfix = nameof(AfterLegacyDamageBlock);
            }

            var damage = FinishShieldHit.FindTarget();
            var start = EnemyOpeningProtection.FindTarget();
            if (block?.ReturnType != typeof(decimal) || damage == null || start == null)
            {
                MainFile.Logger.Warn("HD disabled: a native turn or damage seam is unavailable.");
                return;
            }

            harmony.Patch(block, postfix: new HarmonyMethod(typeof(HiddenCombat), postfix));
            harmony.Patch(damage,
                prefix: new HarmonyMethod(typeof(FinishShieldHit), nameof(FinishShieldHit.Prefix)),
                postfix: new HarmonyMethod(typeof(FinishShieldHit), nameof(FinishShieldHit.Postfix)),
                finalizer: new HarmonyMethod(typeof(FinishShieldHit), nameof(FinishShieldHit.Finalizer)));
            harmony.Patch(start, transpiler: new HarmonyMethod(typeof(EnemyOpeningProtection),
                nameof(EnemyOpeningProtection.Transpiler)) { priority = Priority.Last });
            bindingsInstalled = true;
        }
        catch (Exception error)
        {
            MainFile.Logger.Warn($"HD disabled: could not install native bindings: {error}");
            try { harmony.UnpatchAll(harmony.Id); }
            catch (Exception cleanup) { MainFile.Logger.Warn($"HD binding cleanup was interrupted: {cleanup}"); }
        }
    }

    private static void AfterLegacyDamageBlock(Creature __instance, decimal amount, ValueProp props, ref decimal __result) =>
        AfterDamageBlock(__instance, amount, props, dryRun: false, ref __result);

    // v0.114 calls once to calculate total blocked damage and again to apply it.
    // A preview can also run during a real hit, so dryRun always takes precedence.
    private static void AfterDamageBlock(Creature __instance, decimal amount, ValueProp props, bool dryRun, ref decimal __result)
    {
        if (CurrentLayer(__instance) is not { Remaining: > 0 } layer || props.HasFlag(ValueProp.Unblockable))
            return;

        var spent = PippiChallengeSchedule.HiddenAbsorb(layer.Remaining, amount - __result);
        if (spent == 0) return;
        if (!dryRun)
        {
            if (CurrentHit.Value is not { } hit) return;
            layer.Remaining -= spent;
            if (layer.Remaining == 0) hit.Broken[__instance] = layer;
            Refresh(__instance);
        }
        __result += spent;
    }

    // The original async call captures its own execution context. Nested commands receive
    // independent scopes, and the caller gets its original scope back synchronously.
    private static class FinishShieldHit
    {
        internal static MethodBase? FindTarget()
        {
            var targets = AccessTools.GetDeclaredMethods(typeof(CreatureCmd)).Where(m =>
                m.Name == nameof(CreatureCmd.Damage) && m.GetCustomAttribute<AsyncStateMachineAttribute>() != null &&
                m.GetParameters().Length == 8 && m.GetParameters()[1].ParameterType == typeof(IEnumerable<DamageTargetData>)).ToArray();
            return targets.Length == 1 ? targets[0] : null;
        }

        internal static void Prefix(out HitScope? __state)
        {
            __state = CurrentHit.Value;
            CurrentHit.Value = new HitScope();
        }

        internal static void Postfix(HitScope? __state, ref Task<IEnumerable<DamageResult>> __result)
        {
            var finished = CurrentHit.Value;
            CurrentHit.Value = __state;
            if (finished != null)
                __result = PromoteAfterHit(__result, finished);
        }

        internal static Exception? Finalizer(Exception? __exception, HitScope? __state)
        {
            if (__exception != null)
                CurrentHit.Value = __state;
            return __exception;
        }

        private static async Task<IEnumerable<DamageResult>> PromoteAfterHit(Task<IEnumerable<DamageResult>> native, HitScope hit)
        {
            // No promotion or rollback for a cancelled/failed damage command.
            var result = await native;
            foreach (var (target, old) in hit.Broken)
                PromoteBrokenLayer(target, old, result.Any(d => d.Receiver == target && d.WasTargetKilled));
            return result;
        }
    }

    private static void PromoteBrokenLayer(Creature target, Layer old, bool killed = false)
    {
        if (!Layers.TryGetValue(target, out var current) || !ReferenceEquals(current, old) || old.Remaining != 0)
            return;
        if (target.Monster is Act4.Ppy || killed || !target.IsAlive || !ReferenceEquals(CurrentLayer(target), old))
        {
            InvalidateLayer(target);
            return;
        }

        old.LayerIndex++;
        old.Size = old.Whitecar
            ? AdjustLayer(target, PippiChallengeSchedule.WhitecarShieldLayer(target.MaxHp, old.LayerIndex))
            : PippiChallengeSchedule.HiddenNextLayer(old.Size);
        old.Remaining = old.Size;
        Refresh(target);
    }

    [HarmonyPatch(typeof(Hook), nameof(Hook.AfterSideTurnEnd))]
    private static class ExpireAfterEnemyTurn
    {
        private static void Postfix(ICombatState combatState, CombatSide side, ref Task __result)
        {
            if (side == CombatSide.Enemy && PippiChallengeModes.Hidden(combatState.RunState))
                __result = Expire(__result, combatState);
        }

        private static async Task Expire(Task native, ICombatState combat)
        {
            await native;
            foreach (var enemy in combat.Enemies.ToArray())
                InvalidateLayer(enemy);
        }
    }

    internal static int Remaining(Player player)
    {
        if (player.PlayerCombatState is not { } state || !PippiChallengeModes.Hidden(player.RunState))
            return int.MaxValue;
        return Plays.TryGetValue(state, out var plays) && plays.Turn == state.TurnNumber
            ? Math.Max(0, PlayLimit - plays.Count)
            : PlayLimit;
    }

    // Manual play checks this again in PlayCardAction before payment, not just when it is queued.
    // Native autoplay also consults this hook. Non-HD restrictions keep their own preventer.
    [HarmonyPatch(typeof(Hook), nameof(Hook.ShouldPlay))]
    private static class LimitNewPlays
    {
        private static void Postfix(CardModel card, ref bool __result)
        {
            if (__result && card.IsMutable && card.Owner is { } player && Remaining(player) == 0)
                __result = false;
        }
    }

    [HarmonyPatch(typeof(Hook), nameof(Hook.BeforeCardPlayed))]
    private static class CountNewPlays
    {
        [HarmonyPriority(Priority.First)]
        private static void Prefix(CardPlay cardPlay)
        {
            var player = cardPlay.Player;
            if (cardPlay.PlayIndex != 0 || player.PlayerCombatState is not { } state ||
                !PippiChallengeModes.Hidden(player.RunState))
                return;

            var plays = Plays.GetValue(state, static _ => new TurnPlays());
            if (plays.Turn != state.TurnNumber)
            {
                plays.Turn = state.TurnNumber;
                plays.Count = 0;
            }
            // Count before the card or another BeforeCardPlayed listener can launch a nested
            // autoplay. Repeat resolutions in this wrapper have PlayIndex > 0 and use no slot.
            plays.Count++;
            player.Creature.GetPower<HiddenChallengePower>()?.RefreshCount(true);
        }
    }

    private static class EnemyOpeningProtection
    {
        internal static MethodBase? FindTarget() =>
            AccessTools.Method(typeof(CombatManager), "StartTurn") is { } method
                ? AccessTools.AsyncMoveNext(method)
                : null;

        internal static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
        {
            // The caller awaits this exact hook before setting up players and before their
            // turn-start autoplay. Grant the shield before entering the native hook.
            var native = AccessTools.Method(typeof(Hook), nameof(Hook.BeforeSideTurnStart));
            var wrapped = AccessTools.Method(typeof(EnemyOpeningProtection), nameof(GrantAndStartTurn));
            var code = instructions.ToList();
            var calls = code.Where(op => op.Calls(native)).ToList();
            openingBound = calls.Count == 1;
            if (!openingBound)
            {
                MainFile.Logger.Warn("HD disabled: expected exactly one native combat turn-start hook.");
                return code;
            }
            calls[0].operand = wrapped;
            return code;
        }

        private static async Task GrantAndStartTurn(ICombatState combat, CombatSide side,
            IReadOnlyList<Creature> participants)
        {
            if (side == CombatSide.Player && combat.RoundNumber > 0 &&
                PippiChallengeModes.Hidden(combat.RunState))
            {
                var granted = Grants.GetValue(combat, static _ => new GrantedRounds());
                if (granted.LastRound != combat.RoundNumber)
                {
                    granted.LastRound = combat.RoundNumber;
                    foreach (var enemy in combat.Enemies.ToArray())
                    {
                        InvalidateLayer(enemy);
                        if (!enemy.IsAlive || IsExempt(enemy) || Act4.BanchoCombat.Suppresses(combat, Act4.BanchoMod.Hd))
                            continue;
                        var third = IsThirdForm(enemy);
                        bool whitecar = PippiChallengeModes.Whitecar(combat.RunState);
                        bool boss = enemy.Monster is Act4.Ppy;
                        if (!whitecar && !PippiChallengeSchedule.HiddenShield(combat.RoundNumber, boss || third))
                            continue;
                        var size = AdjustLayer(enemy, boss ? PippiChallengeSchedule.BossShield(enemy.MaxHp, whitecar) : whitecar ? PippiChallengeSchedule.WhitecarShieldLayer(enemy.MaxHp, 0) : PippiChallengeSchedule.HiddenLayer(enemy.MaxHp));
                        Layers.Add(enemy, new Layer { Round = combat.RoundNumber, ThirdForm = third,
                            Whitecar = whitecar, Size = size, Remaining = size });
                        Refresh(enemy);
                    }
                }
            }
            await Hook.BeforeSideTurnStart(combat, side, participants);
        }
    }

    private static int AdjustLayer(Creature enemy, int size) =>
        enemy.Monster is Act4.Ppy && Act4.BanchoCombat.HasKick(enemy.CombatState) ? (size + 1) / 2 : size;
}
