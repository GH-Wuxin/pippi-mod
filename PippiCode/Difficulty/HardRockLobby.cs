using System.Reflection;
using System.Runtime.CompilerServices;
using BaseLib.Utils;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Multiplayer;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Multiplayer.Game;
using MegaCrit.Sts2.Core.Multiplayer.Game.Lobby;
using MegaCrit.Sts2.Core.Runs;

namespace Pippi.PippiCode.Difficulty;

// A lobby message token only. It never enters the run's modifier list or the custom-run modifier pools.
public sealed class HardRockSelection : ModifierModel { }
public sealed class HiddenSelection : ModifierModel { }
public sealed class DoubleTimeSelection : ModifierModel { }
public sealed class NightcoreSelection : ModifierModel { }
public sealed class FlashlightSelection : ModifierModel { }
public sealed class SuddenDeathSelection : ModifierModel { }
public sealed class WhitecarSelection : ModifierModel { }
public sealed class PerfectSelection : ModifierModel { }

internal static class HardRockLobby
{
    private static readonly ConditionalWeakTable<Control, DreadModPanel> Panels = new();
    private static readonly ConditionalWeakTable<StartRunLobby, Selection> Lobbies = new();
    private static readonly ConditionalWeakTable<Player, Selection> StartingPlayers = new();
    private static SavedSpireField<IRunState, bool>? saved;
    private static GameMode dread;

    private sealed class Selection
    {
        public bool Locked;
        public bool Enabled;
        public ChallengeMode Modes;
    }

    public static void Install(Harmony harmony)
    {
        var screen = typeof(RunState).Assembly.GetType("MegaCrit.Sts2.Core.Nodes.Screens.Dread.NDreadScreen");
        if (screen == null || !Enum.TryParse("Dread", out dread)) return;
        var initialized = AccessTools.DeclaredMethod(screen, "AfterInitialized");
        var changed = AccessTools.DeclaredMethod(screen, "ModifiersChanged");
        var starting = AccessTools.DeclaredMethod(screen, "BeginRun");
        if (initialized == null || changed == null || starting == null || AccessTools.Field(screen, "_lobby") == null) return;

        saved = new(() => false, "HardRockV1");
        PippiChallengeModes.Install(harmony);
        PippiTempoCombat.Install(harmony);
        harmony.Patch(initialized, postfix: Own(nameof(Open)));
        harmony.Patch(changed, prefix: Own(nameof(Refresh)));
        harmony.Patch(starting, prefix: Own(nameof(Lock)));
        if (AccessTools.DeclaredMethod(screen, "PlayerChanged") is { } playerChanged)
            harmony.Patch(playerChanged, postfix: Own(nameof(RefreshReadiness)));
        if (AccessTools.DeclaredMethod(screen, "OnSubmenuClosed") is { } closed)
            harmony.Patch(closed, prefix: Own(nameof(Close)));
        harmony.Patch(AccessTools.Method(typeof(StartRunLobby), nameof(StartRunLobby.GeneratePlayers)), postfix: Own(nameof(TagPlayers)));
        harmony.Patch(AccessTools.Method(typeof(RunState), nameof(RunState.CreateForNewRun)), postfix: Own(nameof(Start)));
        HardRockCombat.Install(harmony);
        WhitecarRules.Install();
        HiddenCombat.Install();
    }

    private static HarmonyMethod Own(string name) => new(typeof(HardRockLobby), name);
    internal static bool Active(IRunState? run) => saved != null && run?.GameMode == dread && saved[run];

    private static void Open(Control __instance, StartRunLobby ____lobby)
    {
        // Godot caches Dread. Bind clicks to the current lobby, not the first one.
        var view = Panels.GetValue(__instance, screen =>
        {
            var getLobby = AccessTools.Property(screen.GetType(), "Lobby").GetMethod!
                .CreateDelegate<Func<StartRunLobby?>>(screen);
            return new DreadModPanel(screen, mode => Toggle(getLobby(), mode));
        });
        view.Close();
        Repaint(__instance, ____lobby, animate: false);
    }

    private static void Close(Control __instance)
    {
        if (Panels.TryGetValue(__instance, out var view))
            view.Close();
    }

    private static void RefreshReadiness(Control __instance, StartRunLobby? ____lobby, StartRunLobbyPlayer player)
    {
        if (____lobby != null && player.id == ____lobby.LocalPlayer.id)
            Repaint(__instance, ____lobby, animate: false);
    }

    private static bool Refresh(Control __instance, StartRunLobby ____lobby)
    {
        Repaint(__instance, ____lobby, animate: true);
        // Dread's native listener throws for modifiers; only consume our own token-only updates.
        return ____lobby.Modifiers.Any(m => m is not HardRockSelection && TokenMode(m) == ChallengeMode.None);
    }

    private static void Lock(Control __instance, StartRunLobby ____lobby, ref IReadOnlyList<ModifierModel> modifiers)
    {
        var selection = Lobbies.GetOrCreateValue(____lobby);
        selection.Locked = true;
        // BeginRun carries the host's final snapshot, including for a late joiner.
        selection.Enabled = modifiers.Any(m => m is HardRockSelection);
        var selected = ReadModes(modifiers);
        selection.Modes = PippiChallengeModes.Available(selected);
        if (selected != selection.Modes)
            MainFile.Logger.Warn($"Dread: unavailable challenge bindings were disabled: {selected & ~selection.Modes}.");
        if (selection.Enabled || selected != ChallengeMode.None)
            modifiers = modifiers.Where(m => m is not HardRockSelection && TokenMode(m) == ChallengeMode.None).ToArray();
        Repaint(__instance, ____lobby, animate: false);
    }

    private static void TagPlayers(StartRunLobby __instance, List<Player> __result)
    {
        if (__result.Count > 0 && Lobbies.TryGetValue(__instance, out var selection) && selection.Locked &&
            (selection.Enabled || selection.Modes != ChallengeMode.None))
            StartingPlayers.AddOrUpdate(__result[0], selection);
    }

    private static void Start(RunState __result)
    {
        if (__result.GameMode != dread || __result.Players.Count == 0) return;
        var first = __result.Players[0];
        if (!StartingPlayers.TryGetValue(first, out var selection)) return;
        StartingPlayers.Remove(first);
        if (selection.Enabled) saved![__result] = true;
        PippiChallengeModes.Start(__result, selection.Modes);
    }

    private static ChallengeMode TokenMode(ModifierModel modifier) => modifier switch
    {
        WhitecarSelection => ChallengeMode.Whitecar,
        HiddenSelection => ChallengeMode.Hidden,
        DoubleTimeSelection => ChallengeMode.DoubleTime,
        NightcoreSelection => ChallengeMode.Nightcore,
        FlashlightSelection => ChallengeMode.Flashlight,
        SuddenDeathSelection => ChallengeMode.SuddenDeath,
        PerfectSelection => ChallengeMode.Perfect,
        _ => ChallengeMode.None
    };

    private static ChallengeMode ReadModes(IEnumerable<ModifierModel> modifiers)
    {
        var result = ChallengeMode.None;
        foreach (var modifier in modifiers) result |= TokenMode(modifier);
        if (result.HasFlag(ChallengeMode.Nightcore)) result &= ~ChallengeMode.DoubleTime;
        if (result.HasFlag(ChallengeMode.Perfect)) result &= ~ChallengeMode.SuddenDeath;
        return result;
    }

    private static ChallengeMode Mask(ChallengeMode mode) => mode switch
    {
        ChallengeMode.DoubleTime => ChallengeMode.DoubleTime | ChallengeMode.Nightcore,
        ChallengeMode.SuddenDeath => ChallengeMode.SuddenDeath | ChallengeMode.Perfect,
        _ => mode
    };

    private static ModifierModel? Token(ChallengeMode mode) => mode switch
    {
        ChallengeMode.Whitecar => ModelDb.Modifier<WhitecarSelection>(),
        ChallengeMode.Hidden => ModelDb.Modifier<HiddenSelection>(),
        ChallengeMode.DoubleTime => ModelDb.Modifier<DoubleTimeSelection>(),
        ChallengeMode.Nightcore => ModelDb.Modifier<NightcoreSelection>(),
        ChallengeMode.Flashlight => ModelDb.Modifier<FlashlightSelection>(),
        ChallengeMode.SuddenDeath => ModelDb.Modifier<SuddenDeathSelection>(),
        ChallengeMode.Perfect => ModelDb.Modifier<PerfectSelection>(),
        _ => null
    };

    private static bool Locked(StartRunLobby lobby) =>
        Lobbies.GetOrCreateValue(lobby).Locked || lobby.LocalPlayer.isReady;

    private static void Toggle(StartRunLobby? lobby, ChallengeMode mode)
    {
        if (lobby == null || lobby.GameMode != dread || lobby.NetService.Type == NetGameType.Client ||
            Locked(lobby) || PippiChallengeModes.Available(mode) != mode) return;
        if (mode == ChallengeMode.None)
        {
            var nextHr = lobby.Modifiers.Where(m => m is not HardRockSelection).ToList();
            if (nextHr.Count == lobby.Modifiers.Count) nextHr.Add(ModelDb.Modifier<HardRockSelection>().ToMutable());
            lobby.SetModifiers(nextHr);
            return;
        }
        var mask = Mask(mode);
        var current = ReadModes(lobby.Modifiers) & mask;
        var next = current switch
        {
            ChallengeMode.None => mode,
            ChallengeMode.DoubleTime => ChallengeMode.Nightcore,
            ChallengeMode.SuddenDeath => ChallengeMode.Perfect,
            _ => ChallengeMode.None
        };
        var modifiers = lobby.Modifiers.Where(m => (TokenMode(m) & mask) == 0).ToList();
        if (Token(next) is { } token) modifiers.Add(token.ToMutable());
        lobby.SetModifiers(modifiers);
    }

    private static void Repaint(Control screen, StartRunLobby lobby, bool animate)
    {
        if (!Panels.TryGetValue(screen, out var view))
            return;
        var locked = Locked(lobby);
        view.Refresh(lobby.Modifiers.Any(m => m is HardRockSelection), PippiChallengeModes.Available(ReadModes(lobby.Modifiers)),
            canEdit: !locked && lobby.NetService.Type != NetGameType.Client, locked, animate);
    }
}
