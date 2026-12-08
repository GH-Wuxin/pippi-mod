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
using Pippi.PippiCode.Cards;

namespace Pippi.PippiCode.Character;

[HarmonyPatch]
internal static class PartyReplay
{
    private sealed record Strike(CardModel Card, Creature? Target, int Charge, int EnergyX, int Stars);
    private static readonly ConditionalWeakTable<ICombatState, Dictionary<Player, Strike>> Last = new();
    private static readonly ConditionalWeakTable<CardModel, object> Retarget = new();
    private static readonly Action<CardPlay, Creature?> SetTarget =
        AccessTools.PropertySetter(typeof(CardPlay), nameof(CardPlay.Target)).CreateDelegate<Action<CardPlay, Creature?>>();
    private static readonly Action<CardModel, Creature?> SetCurrent =
        AccessTools.PropertySetter(typeof(CardModel), nameof(CardModel.CurrentTarget)).CreateDelegate<Action<CardModel, Creature?>>();

    internal static async Task Play(PlayerChoiceContext context, CardModel card, Creature? target, bool captured = false)
    {
        Retarget.Add(card, new object());
        try { await CardCmd.AutoPlay(context, card, target, skipXCapture: captured); }
        finally { Retarget.Remove(card); }
    }

    [HarmonyPrefix, HarmonyPatch(typeof(Hook), nameof(Hook.BeforeSideTurnStart))]
    private static void Reset(ICombatState combatState, CombatSide side)
    {
        if (side == CombatSide.Player) Last.Remove(combatState);
    }

    [HarmonyPrefix, HarmonyPriority(Priority.First), HarmonyPatch(typeof(Hook), nameof(Hook.BeforeCardPlayed))]
    private static void Before(ICombatState combatState, CardPlay cardPlay)
    {
        var card = cardPlay.Card;
        if (!cardPlay.IsFirstInSeries && card.TargetType == TargetType.AnyEnemy && Retarget.TryGetValue(card, out _))
        {
            // Native replays carry the original target. Keep the replacement until it too is gone.
            var target = card.CurrentTarget;
            if (target?.IsHittable != true && combatState.HittableEnemies.Count > 0)
                target = cardPlay.Player.RunState.Rng.CombatTargets.NextItem(combatState.HittableEnemies);
            if (target != null)
            {
                SetTarget(cardPlay, target);
                SetCurrent(card, target);
            }
        }
        if (combatState.Players.Count < 2 || card.Type != CardType.Attack) return;
        Last.GetOrCreateValue(combatState)[cardPlay.Player] = new Strike(card, cardPlay.Target,
            (card as WaitForApproach)?.HeldDamage ?? 0, card.EnergyCost.CostsX ? card.EnergyCost.CapturedXValue : 0,
            card.LastStarsSpent);
    }

    internal static async Task Collaborate(PlayerChoiceContext context, ICombatState combat, int plays)
    {
        if (!Last.TryGetValue(combat, out var history)) return;
        // Take the whole lineup first. Earlier plays may themselves launch attacks.
        var lineup = combat.Players.Select(p => (Player: p, Attack: history.GetValueOrDefault(p))).ToArray();
        int seat = 0;
        foreach (var (player, attack) in lineup)
        {
            int color = seat++;
            if (CombatManager.Instance.IsOverOrEnding) break;
            if (attack == null || player.Creature.IsDead || Difficulty.HiddenCombat.Remaining(player) == 0 ||
                !Hook.ShouldPlay(combat, attack.Card, out _, AutoPlayType.Default)) continue;
            var copy = attack.Card.CreateDupe(player);
            copy.BaseReplayCount += plays - 1;
            if (copy is WaitForApproach approach) approach.RestoreReplayDamage(attack.Charge);
            if (copy.EnergyCost.CostsX) copy.EnergyCost.CapturedXValue = attack.EnergyX;
            copy.LastStarsSpent = attack.Stars;
            var target = attack.Target;
            if (copy.TargetType == TargetType.AnyEnemy && target?.IsHittable != true)
                target = player.RunState.Rng.CombatTargets.NextItem(combat.HittableEnemies);
            if (copy.TargetType == TargetType.AnyAlly && target?.IsAlive != true) target = null;
            PartyVisuals.Hit(player.Creature, target, color);
            await Play(context, copy, target, true);
        }
    }
}
