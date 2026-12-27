using System.Runtime.CompilerServices;
using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Characters;
using MegaCrit.Sts2.Core.Multiplayer.Game;
using MegaCrit.Sts2.Core.Multiplayer.Game.Lobby;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Saves;
using MegaCrit.Sts2.Core.ValueProps;
using Pippi.PippiCode.Ancients;
using Pippi.PippiCode.Settings;
using Pippi.PippiCode.Monsters;

namespace Pippi.PippiCode.Character;

// Ranked keeps the original modifier ID for lobby packets, saves, reconnects and replays.
// Loved runs continue to omit this modifier.
public sealed class PippiLightRules : ModifierModel
{
    // A new ModifierModel type changes the multiplayer model table, even if it is
    // never saved. Only the top bar gets this detached copy of the existing model.
    private bool _lovedBadge;

    internal static PippiLightRules CreateLovedBadge()
    {
        var badge = (PippiLightRules)ModelDb.Modifier<PippiLightRules>().ToMutable();
        badge._lovedBadge = true;
        return badge;
    }

    public override bool ShouldReceiveCombatHooks => !_lovedBadge;
    protected override string IconPath => MainFile.ResPath + (_lovedBadge ? "/images/ui/pippi_loved.svg" : "/images/ui/pippi_light.png");
    public override LocString Title => _lovedBadge ? new("modifiers", "PIPPI_LOVED_RULES.title") : base.Title;
    public override LocString Description => _lovedBadge ? new("modifiers", "PIPPI_LOVED_RULES.description") : base.Description;

    public override decimal ModifyDamageMultiplicative(Creature? target, decimal amount, ValueProp props,
        Creature? dealer, CardModel? cardSource, CardPlay? cardPlay)
    {
        if (!props.IsPoweredAttack() || dealer == null || target?.Side == dealer.Side) return 1m;
        // A card preview may have a dealer but no selected target.
        var player = dealer.Side == CombatSide.Player ? dealer : target;
        return ChartRules.DoublesAttacks(player) ? 2m : 1m;
    }

    public override Task AfterCombatEnd(CombatRoom room)
    {
        foreach (var player in room.CombatState.Players)
            ChartRules.LeaveStance(player.Creature);
        return Task.CompletedTask;
    }
}

internal static class LightMode
{
    private sealed record Choice(bool Light, bool PippiAncientsOnly, bool PippiBossesOnly, bool NormalParty,
        ExcludedEncounter Excluded);
    private static readonly ConditionalWeakTable<StartRunLobby, Choice> LobbyChoices = new();
    private static readonly ConditionalWeakTable<Player, Choice> StartingPlayers = new();
    private static readonly AsyncLocal<bool?> Context = new();
    internal static bool Active(IRunState? run) => run?.Modifiers?.Any(m => m is PippiLightRules) == true;

    [HarmonyPatch(typeof(NTopBar), nameof(NTopBar.Initialize))]
    private static class ModeIndicator
    {
        // Native visibility and icon creation both read this list. Keep all other modifiers in order.
        private static IReadOnlyList<ModifierModel> ForDisplay(IRunState run)
        {
            var modifiers = run.Modifiers;
            if (Active(run))
                return modifiers.Where(m => m is not PippiLightRules).ToArray();
            if (run.Players.Any(p => p.Character is Pippi))
                return [.. modifiers, PippiLightRules.CreateLovedBadge()];
            return modifiers;
        }

        private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions) =>
            instructions.MethodReplacer(
                AccessTools.PropertyGetter(typeof(IRunState), nameof(IRunState.Modifiers)),
                AccessTools.Method(typeof(ModeIndicator), nameof(ForDisplay)));
    }

    internal static bool IsPippiConfig(ModifierModel modifier) => modifier is PippiLightRules or PippiAncientRules or PippiBossRules;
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

    private static void AddConfiguredChoices(StartRunLobby lobby, List<ModifierModel> modifiers)
    {
        if (lobby.Players.Count > 1 && !PippiAudioSettings.FastParty && !modifiers.Any(m => m is NormalPartyPresentation))
            modifiers.Add(ModelDb.Modifier<NormalPartyPresentation>().ToMutable());
        if (PippiAudioSettings.LightMode && CanStartWithPippi(lobby) && !modifiers.Any(m => m is PippiLightRules))
            modifiers.Add(ModelDb.Modifier<PippiLightRules>().ToMutable());
        if (PippiAudioSettings.PippiAncientsOnly && !modifiers.Any(m => m is PippiAncientRules))
            modifiers.Add(ModelDb.Modifier<PippiAncientRules>().ToMutable());
        if (PippiAudioSettings.PippiBossesOnly && !modifiers.Any(m => m is PippiBossRules))
            modifiers.Add(ModelDb.Modifier<PippiBossRules>().ToMutable());
        var excluded = EncounterSettings.Configured;
        if (excluded != ExcludedEncounter.None && CanStartWithPippi(lobby))
        {
            var selection = (PippiEncounterSelection)ModelDb.Modifier<PippiEncounterSelection>().ToMutable();
            selection.PippiExcludedEncounters = (int)excluded;
            modifiers.Add(selection);
        }
    }

    [HarmonyPatch(typeof(StartRunLobby), "BeginRunForAllPlayers")]
    private static class HostChoice
    {
        private static void Prefix(StartRunLobby __instance, ref List<ModifierModel> modifiers)
        {
            modifiers = [.. modifiers];
            AddConfiguredChoices(__instance, modifiers);
        }
    }

    [HarmonyPatch(typeof(StartRunLobby), "BeginRunLocally")]
    private static class ReceiveChoice
    {
        private static void Prefix(StartRunLobby __instance, ref List<ModifierModel> modifiers)
        {
            if (__instance.NetService.Type == NetGameType.Singleplayer)
            {
                modifiers = [.. modifiers];
                AddConfiguredChoices(__instance, modifiers);
            }
            LobbyChoices.AddOrUpdate(__instance, new(modifiers.Any(m => m is PippiLightRules),
                modifiers.Any(m => m is PippiAncientRules), modifiers.Any(m => m is PippiBossRules),
                modifiers.Any(m => m is NormalPartyPresentation),
                (ExcludedEncounter)(modifiers.OfType<PippiEncounterSelection>().FirstOrDefault()?.PippiExcludedEncounters ?? 0)));
            // The standard/Dread screens discard all lobby modifiers. Carry our selection
            // through their generated players, then attach the real marker to the new run.
            modifiers = modifiers.Where(m => !IsPippiConfig(m) && m is not (NormalPartyPresentation or PippiEncounterSelection)).ToList();
        }
    }

    [HarmonyPatch(typeof(StartRunLobby), nameof(StartRunLobby.GeneratePlayers))]
    private static class StartingDeck
    {
        private static void Prefix(StartRunLobby __instance, out bool? __state) =>
            __state = Enter(LobbyChoices.TryGetValue(__instance, out var choice) ? choice.Light : PippiAudioSettings.LightMode);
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
        private static void Prefix(IReadOnlyList<Player> players, ref IReadOnlyList<ModifierModel> modifiers,
            GameMode gameMode, bool isCustom, out (bool? Previous, ExcludedEncounter Excluded) __state)
        {
            var choice = players.Count > 0 && StartingPlayers.TryGetValue(players[0], out var fromLobby)
                ? fromLobby
                : new Choice(players.Count == 1 && players[0].Character is Pippi && PippiAudioSettings.LightMode,
                    players.Count == 1 && PippiAudioSettings.PippiAncientsOnly,
                    players.Count == 1 && PippiAudioSettings.PippiBossesOnly, false,
                    players.Count == 1 ? EncounterSettings.Configured : ExcludedEncounter.None);
            if (choice.Light && players.Any(p => p.Character is Pippi) && !modifiers.Any(m => m is PippiLightRules))
                modifiers = [.. modifiers, ModelDb.Modifier<PippiLightRules>().ToMutable()];
            if (choice.PippiAncientsOnly && !isCustom && gameMode is (GameMode.Standard or GameMode.Dread) &&
                modifiers.All(IsPippiConfig) && !modifiers.Any(m => m is PippiAncientRules))
                modifiers = [.. modifiers, ModelDb.Modifier<PippiAncientRules>().ToMutable()];
            if (choice.PippiBossesOnly && !isCustom && gameMode is (GameMode.Standard or GameMode.Dread) &&
                !modifiers.Any(m => m is PippiBossRules))
                modifiers = [.. modifiers, ModelDb.Modifier<PippiBossRules>().ToMutable()];
            __state = (Enter(modifiers.Any(m => m is PippiLightRules)), choice.Excluded);
        }
        private static void Postfix(IReadOnlyList<Player> players, RunState __result,
            (bool? Previous, ExcludedEncounter Excluded) __state)
        {
            EncounterSettings.Start(__result, __state.Excluded);
            if (players.Count == 0 || !StartingPlayers.TryGetValue(players[0], out var choice)) return;
            StartingPlayers.Remove(players[0]);
            FastPresentation.Start(__result, choice.NormalParty);
        }
        private static void Finalizer((bool? Previous, ExcludedEncounter Excluded) __state) => Context.Value = __state.Previous;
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
