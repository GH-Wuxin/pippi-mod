using System.Runtime.CompilerServices;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Characters;
using MegaCrit.Sts2.Core.Multiplayer.Game;
using MegaCrit.Sts2.Core.Multiplayer.Game.Lobby;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Saves;
using Pippi.PippiCode.Settings;

namespace Pippi.PippiCode.Character;

// A native run modifier travels in the host's start packet, saves, reconnects and replays.
public sealed class PippiLightRules : ModifierModel
{
    public override bool ShouldReceiveCombatHooks => false;
    protected override string IconPath => MainFile.ResPath + "/images/ui/one_note.tres";
}

internal static class LightMode
{
    private sealed record Choice(bool Enabled);
    private static readonly ConditionalWeakTable<StartRunLobby, Choice> LobbyChoices = new();
    private static readonly ConditionalWeakTable<Player, Choice> StartingPlayers = new();
    private static readonly AsyncLocal<bool?> Context = new();
    internal static bool Active(IRunState? run) => run?.Modifiers.Any(m => m is PippiLightRules) == true;
    private static bool CanStartWithPippi(StartRunLobby lobby) =>
        lobby.Players.Any(p => p.character is Pippi or RandomCharacter or RotatingCharacter);
    internal static bool For(Player? player) => player?.RunState is RunState run ? Active(run) : Current;
    internal static bool Current => Context.Value ?? (RunManager.Instance.DebugOnlyGetState() is { } run
        ? Active(run) : PippiAudioSettings.LightMode);
    private static bool? Enter(bool value)
    {
        bool? old = Context.Value;
        Context.Value = value;
        return old;
    }

    [HarmonyPatch(typeof(StartRunLobby), "BeginRunForAllPlayers")]
    private static class HostChoice
    {
        private static void Prefix(StartRunLobby __instance, ref List<ModifierModel> modifiers)
        {
            if (PippiAudioSettings.LightMode && CanStartWithPippi(__instance) &&
                !modifiers.Any(m => m is PippiLightRules))
                modifiers = [.. modifiers, ModelDb.Modifier<PippiLightRules>().ToMutable()];
        }
    }

    [HarmonyPatch(typeof(StartRunLobby), "BeginRunLocally")]
    private static class ReceiveChoice
    {
        private static void Prefix(StartRunLobby __instance, ref List<ModifierModel> modifiers)
        {
            bool solo = __instance.NetService.Type == NetGameType.Singleplayer;
            if (solo && PippiAudioSettings.LightMode && CanStartWithPippi(__instance) &&
                !modifiers.Any(m => m is PippiLightRules))
                modifiers = [.. modifiers, ModelDb.Modifier<PippiLightRules>().ToMutable()];
            LobbyChoices.AddOrUpdate(__instance, new(modifiers.Any(m => m is PippiLightRules)));
            // The standard/Dread screens discard all lobby modifiers. Carry our selection
            // through their generated players, then attach the real marker to the new run.
            if (modifiers.Any(m => m is PippiLightRules))
                modifiers = modifiers.Where(m => m is not PippiLightRules).ToList();
        }
    }

    [HarmonyPatch(typeof(StartRunLobby), nameof(StartRunLobby.GeneratePlayers))]
    private static class StartingDeck
    {
        private static void Prefix(StartRunLobby __instance, out bool? __state) =>
            __state = Enter(LobbyChoices.TryGetValue(__instance, out var choice) ? choice.Enabled : PippiAudioSettings.LightMode);
        private static void Postfix(StartRunLobby __instance, List<Player> __result)
        {
            if (__result.Count > 0 && LobbyChoices.TryGetValue(__instance, out var choice))
                StartingPlayers.AddOrUpdate(__result[0], choice);
        }
        private static void Finalizer(bool? __state) => Context.Value = __state;
    }

    [HarmonyPatch(typeof(Player), nameof(Player.CreateForNewRun), [typeof(CharacterModel), typeof(MegaCrit.Sts2.Core.Unlocks.UnlockState), typeof(ulong)])]
    private static class NewPlayer
    {
        private static void Prefix(out bool? __state) => __state = Enter(Context.Value ?? PippiAudioSettings.LightMode);
        private static void Finalizer(bool? __state) => Context.Value = __state;
    }

    [HarmonyPatch(typeof(RunState), nameof(RunState.CreateForNewRun))]
    private static class NewRun
    {
        private static void Prefix(IReadOnlyList<Player> players, ref IReadOnlyList<ModifierModel> modifiers, out bool? __state)
        {
            bool selected = players.Count > 0 && StartingPlayers.TryGetValue(players[0], out var choice)
                ? choice.Enabled : players.Count == 1 && players[0].Character is Pippi && PippiAudioSettings.LightMode;
            if (players.Count > 0) StartingPlayers.Remove(players[0]);
            if (selected && players.Any(p => p.Character is Pippi) && !modifiers.Any(m => m is PippiLightRules))
                modifiers = [.. modifiers, ModelDb.Modifier<PippiLightRules>().ToMutable()];
            __state = Enter(modifiers.Any(m => m is PippiLightRules));
        }
        private static void Finalizer(bool? __state) => Context.Value = __state;
    }

    [HarmonyPatch(typeof(RunState), nameof(RunState.FromSerializable))]
    private static class Restore
    {
        private static void Prefix(SerializableRun __0, out bool? __state) =>
            __state = Enter(__0.Modifiers.Any(m => m.Id == ModelDb.Modifier<PippiLightRules>().Id));
        private static void Finalizer(bool? __state) => Context.Value = __state;
    }

    [HarmonyPatch(typeof(MegaCrit.Sts2.Core.Combat.CombatState), nameof(MegaCrit.Sts2.Core.Combat.CombatState.CreateCard), [typeof(CardModel), typeof(Player)])]
    private static class CombatCard
    {
        private static void Prefix(MegaCrit.Sts2.Core.Combat.CombatState __instance, out bool? __state) => __state = Enter(Active(__instance.RunState));
        private static void Finalizer(bool? __state) => Context.Value = __state;
    }

    [HarmonyPatch]
    private static class OwnedCard
    {
        private static IEnumerable<System.Reflection.MethodBase> TargetMethods()
        {
            yield return AccessTools.Method(typeof(RunState), nameof(RunState.LoadCard));
            yield return AccessTools.Method(typeof(RunState), nameof(RunState.CreateCard), [typeof(CardModel), typeof(Player)]);
        }
        private static void Prefix(RunState __instance, out bool? __state) => __state = Enter(Active(__instance));
        private static void Finalizer(bool? __state) => Context.Value = __state;
    }
}
