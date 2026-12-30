using System.Runtime.CompilerServices;
using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.Models;
using Pippi.PippiCode.Powers;

namespace Pippi.PippiCode.Character;

// Advance on the shared action stream. UI focus and the order in which clients
// receive inputs must never choose the next player.
[HarmonyPatch]
internal static class PartyRelay
{
    private sealed class Relay(Player starter)
    {
        internal readonly Player Starter = starter;
        internal Player Current = starter;
        internal bool Ending;
    }
    private static readonly ConditionalWeakTable<ICombatState, Relay> Relays = new();

    private static bool TryActive(ICombatState combat, out Relay relay) =>
        Relays.TryGetValue(combat, out relay!) && relay.Starter.Creature.ActivePower<TagCoOpPower>() != null;

    internal static void Start(ICombatState combat, Player player)
    {
        Relays.Remove(combat);
        var relay = new Relay(player);
        Relays.Add(combat, relay);
        Refresh(combat);
        PartyVisuals.Attach(combat);
        if (combat.Players.Any(p => Eligible(p) && CombatManager.Instance.IsPlayerReadyToEndTurn(p)))
            EndOthers(combat, relay);
    }

    internal static void Stop(ICombatState combat, Player owner)
    {
        if (!Relays.TryGetValue(combat, out var relay) || relay.Starter != owner) return;
        Relays.Remove(combat);
        var previous = combat.Players.FirstOrDefault(p => p != owner && p.Creature.HasPower<TagCoOpPower>());
        if (previous != null) Start(combat, previous);
        else Refresh(combat);
    }

    [HarmonyPostfix, HarmonyPatch(typeof(Hook), nameof(Hook.ShouldDraw))]
    private static void LimitDraw(ICombatState __0, bool __2, ref AbstractModel? __3, ref bool __result)
    {
        if (!__result || __2 || !TryActive(__0, out var relay) || !LightMode.For(relay.Starter)) return;
        __3 = relay.Starter.Creature.GetPower<TagCoOpPower>();
        __result = false;
    }

    internal static Player? Current(ICombatState combat)
    {
        if (!TryActive(combat, out var relay) || relay.Ending) return null;
        return Eligible(relay.Current) ? relay.Current : Next(combat, relay.Current);
    }

    private static bool Eligible(Player p) => p.Creature.IsAlive && CombatManager.Instance.IsPartOfPlayerTurn(p);

    internal static Player? Next(ICombatState combat, Player current)
    {
        var seats = combat.Players;
        int index = 0;
        while (index < seats.Count && seats[index] != current) index++;
        for (int offset = 1; offset <= seats.Count; offset++)
        {
            var player = seats[(index + offset) % seats.Count];
            if (Eligible(player)) return player;
        }
        return null;
    }

    internal static void Refresh(ICombatState combat)
    {
        foreach (var player in combat.Players)
            if (player.PlayerCombatState is { } state)
                foreach (var card in state.Hand.Cards.ToArray()) card.InvokeEnergyCostChanged();
    }

    [HarmonyPrefix, HarmonyPatch(typeof(Hook), nameof(Hook.BeforeSideTurnStart))]
    private static void NewTurn(ICombatState combatState, CombatSide side)
    {
        if (side != CombatSide.Player || !Relays.TryGetValue(combatState, out var relay)) return;
        relay.Ending = false;
        relay.Current = relay.Starter;
    }

    [HarmonyPostfix, HarmonyPatch(typeof(Hook), nameof(Hook.ShouldPlay))]
    private static void TurnGate(ICombatState combatState, AutoPlayType autoPlayType, CardModel card,
        ref AbstractModel? preventer, ref bool __result)
    {
        if (!__result || autoPlayType != AutoPlayType.None || !TryActive(combatState, out var relay) ||
            Current(combatState) == card.Owner) return;
        preventer = relay.Starter.Creature.GetPower<TagCoOpPower>();
        __result = false;
    }

    // Capture the original player before Host Rotate transfers ownership. When TAG
    // itself starts, no existing relay is advanced and its caster keeps first play.
    private sealed record Play(ICombatState Combat, Relay Relay, Player Player);

    [HarmonyPrefix, HarmonyPatch(typeof(CardModel), nameof(CardModel.OnPlayWrapper))]
    private static void Begin(CardModel __instance, bool isAutoPlay, out Play? __state)
    {
        __state = !isAutoPlay && __instance.CombatState is { } combat && TryActive(combat, out var relay)
            ? new Play(combat, relay, __instance.Owner) : null;
    }

    [HarmonyPostfix, HarmonyPatch(typeof(CardModel), nameof(CardModel.OnPlayWrapper))]
    private static void Finish(Play? __state, ref Task __result)
    {
        if (__state != null) __result = Pass(__result, __state);
    }

    private static async Task Pass(Task previous, Play play)
    {
        await previous;
        if (!TryActive(play.Combat, out var relay) || relay != play.Relay || relay.Ending ||
            CombatManager.Instance.IsOverOrEnding) return;
        relay.Current = Next(play.Combat, play.Player) ?? play.Player;
        Refresh(play.Combat);
        PartyVisuals.Pass(play.Player, relay.Current);
        if (CombatManager.Instance.IsPlayerReadyToEndTurn(relay.Current))
            EndOthers(play.Combat, relay);
    }

    [HarmonyPrefix, HarmonyPatch(typeof(PlayerCmd), nameof(PlayerCmd.EndTurn))]
    private static void LockEnd(Player player, ref bool canBackOut)
    {
        if (player.Creature.CombatState is { } combat && TryActive(combat, out _))
            canBackOut = false;
    }

    [HarmonyPostfix, HarmonyPatch(typeof(PlayerCmd), nameof(PlayerCmd.EndTurn))]
    private static void End(Player player)
    {
        if (player.Creature.CombatState is { CurrentSide: CombatSide.Player } combat && Eligible(player) &&
            TryActive(combat, out var relay) && !relay.Ending)
            EndOthers(combat, relay);
    }

    private static void EndOthers(ICombatState combat, Relay relay)
    {
        relay.Ending = true;
        foreach (var player in combat.Players.ToArray())
            if (Eligible(player) && !CombatManager.Instance.IsPlayerReadyToEndTurn(player))
                PlayerCmd.EndTurn(player, false);
    }

    private static bool Free(CardModel card) => card.IsMutable && card.CombatState is { } combat &&
        TryActive(combat, out _);

    [HarmonyPostfix, HarmonyPriority(Priority.Last), HarmonyPatch(typeof(Hook), nameof(Hook.ModifyEnergyCostInCombat))]
    private static void Energy(ICombatState combatState, ref decimal __result)
    {
        if (__result > 0 && TryActive(combatState, out _)) __result = 0;
    }

    [HarmonyPostfix, HarmonyPriority(Priority.Last), HarmonyPatch(typeof(CardEnergyCost), nameof(CardEnergyCost.GetAmountToSpend))]
    private static void EnergyX(CardModel ____card, ref int __result)
    {
        if (__result > 0 && Free(____card)) __result = 0;
    }

    [HarmonyPostfix, HarmonyPriority(Priority.Last), HarmonyPatch(typeof(CardModel), nameof(CardModel.GetStarCostWithModifiers))]
    private static void Stars(CardModel __instance, ref int __result)
    {
        if (__result > 0 && Free(__instance)) __result = 0;
    }
}
