using System.Reflection;
using System.Runtime.CompilerServices;
using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Monsters;
using MegaCrit.Sts2.Core.Models.Powers;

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

    [HarmonyPatch(typeof(Hook), "ModifyDamageInternal")]
    private static class ThirdFormDamage
    {
        [HarmonyPriority(Priority.Last)]
        private static void Postfix(ICombatState? combatState, Creature? target,
            ModifyDamageHookType modifyDamageHookType, ref decimal __result)
        {
            // Final target-specific damage before Block, not an extra HP-loss
            // hook. Native Intangible (e.g. Nemesis) still caps at one when active.
            if (combatState == null || target is not { IsEnemy: true } || __result <= 0m ||
                (modifyDamageHookType & ModifyDamageHookType.Cap) == 0 ||
                !PippiChallengeModes.Hidden(combatState.RunState) || !IsThirdForm(target))
                return;

            __result = Math.Ceiling(__result / 2m);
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
            MainFile.Logger.Warn("HD: could not locate combat turn start; enemy Intangible was not installed.");
            return false;
        }

        private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
        {
            // The caller awaits this exact hook before setting up players and before their
            // turn-start autoplay. Await the Intangible grant before entering the native hook.
            var native = AccessTools.Method(typeof(Hook), nameof(Hook.BeforeSideTurnStart));
            var wrapped = AccessTools.Method(typeof(EnemyOpeningProtection), nameof(GrantAndStartTurn));
            var code = instructions.ToList();
            var calls = code.Where(op => op.Calls(native)).ToList();
            if (calls.Count != 1)
            {
                MainFile.Logger.Warn("HD: could not locate the combat turn-start hook; enemy Intangible was not installed.");
                return code;
            }
            calls[0].operand = wrapped;
            return code;
        }

        private static async Task GrantAndStartTurn(ICombatState combat, CombatSide side,
            IReadOnlyList<Creature> participants)
        {
            if (side == CombatSide.Player && PippiChallengeSchedule.Hidden(combat.RoundNumber) &&
                PippiChallengeModes.Hidden(combat.RunState))
            {
                var granted = Grants.GetValue(combat, static _ => new GrantedRounds());
                if (granted.LastRound != combat.RoundNumber)
                {
                    // Extra player turns do not advance RoundNumber. Do not stack the grant on those.
                    granted.LastRound = combat.RoundNumber;
                    var context = new ThrowingPlayerChoiceContext();
                    foreach (var enemy in combat.Enemies.ToArray())
                        // Intangible lasts through the next enemy turn. Don't extend a native
                        // copy into an off-round by adding another stack of the same effect.
                        if (enemy.IsAlive && !IsThirdForm(enemy) && !enemy.HasPower<IntangiblePower>())
                            await PowerCmd.Apply<IntangiblePower>(context, enemy, 1, enemy, null, silent: true);
                }
            }
            await Hook.BeforeSideTurnStart(combat, side, participants);
        }
    }
}
