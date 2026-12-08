using System.Reflection;
using System.Runtime.CompilerServices;
using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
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
    private static bool damageBound;

    internal static bool IsExempt(Creature creature) => creature.Monster is (SkulkingColony or Exoskeleton) &&
        !PippiChallengeModes.Whitecar(creature.CombatState?.RunState);
    internal static int VisibleLayer(Creature creature) =>
        Layers.TryGetValue(creature, out var layer) ? layer.Remaining : 0;

    private static void Refresh(Creature creature) => HiddenBlockHud.Refresh(creature);

    internal static void InvalidateLayer(Creature creature)
    {
        if (Layers.Remove(creature))
            Refresh(creature);
    }

    internal static void Install(Harmony harmony)
    {
        const BindingFlags instance = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;
        const string name = nameof(Creature.DamageBlockInternal);
        var target = typeof(Creature).GetMethod(name, instance, [typeof(decimal), typeof(ValueProp), typeof(bool)]);
        var postfix = nameof(AfterDamageBlock);
        if (target is null)
        {
            // v0.113 resolves and applies a hit in one call.
            target = typeof(Creature).GetMethod(name, instance, [typeof(decimal), typeof(ValueProp)]);
            postfix = nameof(AfterLegacyDamageBlock);
        }
        if (target?.ReturnType != typeof(decimal))
        {
            MainFile.Logger.Warn("HD: could not find the game's block damage method; shield disabled.");
            return;
        }

        damageBound = harmony.Patch(target, postfix: new HarmonyMethod(typeof(HiddenCombat), postfix)) != null;
    }

    private static void AfterLegacyDamageBlock(Creature __instance, decimal amount, ValueProp props, ref decimal __result) =>
        AfterDamageBlock(__instance, amount, props, dryRun: false, ref __result);

    // v0.114 calls once to calculate total blocked damage and again to apply it.
    // A preview can also run during a real hit, so dryRun always takes precedence.
    private static void AfterDamageBlock(Creature __instance, decimal amount, ValueProp props, bool dryRun, ref decimal __result)
    {
        if (!Layers.TryGetValue(__instance, out var layer) || layer.Remaining <= 0 ||
            props.HasFlag(ValueProp.Unblockable) || __instance.CombatState?.RoundNumber != layer.Round ||
            layer.ThirdForm != IsThirdForm(__instance))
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
    [HarmonyPatch]
    private static class FinishShieldHit
    {
        private static MethodBase TargetMethod() => AccessTools.GetDeclaredMethods(typeof(CreatureCmd)).Single(m =>
            m.Name == nameof(CreatureCmd.Damage) && m.GetCustomAttribute<AsyncStateMachineAttribute>() != null &&
            m.GetParameters().Length == 8 && m.GetParameters()[1].ParameterType == typeof(IEnumerable<DamageTargetData>));

        private static void Prefix(out HitScope? __state)
        {
            __state = CurrentHit.Value;
            CurrentHit.Value = new HitScope();
        }

        private static void Postfix(HitScope? __state, ref Task<IEnumerable<DamageResult>> __result)
        {
            var finished = CurrentHit.Value;
            CurrentHit.Value = __state;
            if (finished != null)
                __result = PromoteAfterHit(__result, finished);
        }

        private static Exception? Finalizer(Exception? __exception, HitScope? __state)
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
            {
                if (!Layers.TryGetValue(target, out var current) || !ReferenceEquals(current, old))
                    continue;
                if (target.Monster is Act4.Ppy || !target.IsAlive || result.Any(d => d.Receiver == target && d.WasTargetKilled) ||
                    target.CombatState?.RoundNumber != old.Round || IsThirdForm(target) != old.ThirdForm)
                {
                    InvalidateLayer(target);
                    continue;
                }
                old.Size = old.Whitecar
                    ? AdjustLayer(target, PippiChallengeSchedule.WhitecarShieldLayer(target.MaxHp, ++old.LayerIndex))
                    : PippiChallengeSchedule.HiddenNextLayer(old.Size);
                old.Remaining = old.Size;
                Refresh(target);
            }
            return result;
        }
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

    [HarmonyPatch]
    private static class EnemyOpeningProtection
    {
        private static MethodBase? TargetMethod() =>
            AccessTools.Method(typeof(CombatManager), "StartTurn") is { } method
                ? AccessTools.AsyncMoveNext(method)
                : null;

        private static bool Prepare()
        {
            if (TargetMethod() != null)
                return true;
            MainFile.Logger.Warn("HD: could not locate combat turn start; enemy shield was not installed.");
            return false;
        }

        private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
        {
            // The caller awaits this exact hook before setting up players and before their
            // turn-start autoplay. Grant the shield before entering the native hook.
            var native = AccessTools.Method(typeof(Hook), nameof(Hook.BeforeSideTurnStart));
            var wrapped = AccessTools.Method(typeof(EnemyOpeningProtection), nameof(GrantAndStartTurn));
            var code = instructions.ToList();
            var calls = code.Where(op => op.Calls(native)).ToList();
            if (calls.Count != 1)
            {
                MainFile.Logger.Warn("HD: could not locate the combat turn-start hook; enemy shield was not installed.");
                return code;
            }
            calls[0].operand = wrapped;
            return code;
        }

        private static async Task GrantAndStartTurn(ICombatState combat, CombatSide side,
            IReadOnlyList<Creature> participants)
        {
            if (damageBound && side == CombatSide.Player && combat.RoundNumber > 0 &&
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
