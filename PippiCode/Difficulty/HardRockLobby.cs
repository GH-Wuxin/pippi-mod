using System.Reflection;
using System.Runtime.CompilerServices;
using BaseLib.Utils;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Multiplayer.Game;
using MegaCrit.Sts2.Core.Multiplayer.Game.Lobby;
using MegaCrit.Sts2.Core.Runs;

namespace Pippi.PippiCode.Difficulty;

// A lobby message token only. It never enters the run's modifier list or the custom-run modifier pools.
public sealed class HardRockSelection : ModifierModel { }

internal static class HardRockLobby
{
    private const string ButtonName = "PippiHardRock";
    private static readonly ConditionalWeakTable<StartRunLobby, Selection> Lobbies = new();
    private static readonly ConditionalWeakTable<Player, Selection> StartingPlayers = new();
    private static SavedSpireField<IRunState, bool>? saved;
    private static GameMode dread;

    private sealed class Selection
    {
        public bool Locked;
        public bool Enabled;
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
        harmony.Patch(initialized, postfix: Own(nameof(Open)));
        harmony.Patch(changed, prefix: Own(nameof(Refresh)));
        harmony.Patch(starting, prefix: Own(nameof(Lock)));
        harmony.Patch(AccessTools.Method(typeof(StartRunLobby), nameof(StartRunLobby.GeneratePlayers)), postfix: Own(nameof(TagPlayers)));
        harmony.Patch(AccessTools.Method(typeof(RunState), nameof(RunState.CreateForNewRun)), postfix: Own(nameof(Start)));
        HardRockCombat.Install(harmony);
    }

    private static HarmonyMethod Own(string name) => new(typeof(HardRockLobby), name);
    internal static bool Active(IRunState? run) => saved != null && run?.GameMode == dread && saved[run];

    private static void Open(Control __instance, StartRunLobby ____lobby)
    {
        var screen = __instance;
        var lobby = ____lobby;
        // Godot caches this screen; a newly constructed lobby always starts with its own selection.
        var button = screen.GetNodeOrNull<TextureButton>(ButtonName);
        if (button == null)
        {
            button = new TextureButton
            {
                Name = ButtonName, TextureNormal = GD.Load<Texture2D>(MainFile.ResPath + "/images/ui/hard_rock.png"),
                IgnoreTextureSize = true, StretchMode = TextureButton.StretchModeEnum.KeepAspectCentered,
                TooltipText = "困难模式", MouseFilter = Control.MouseFilterEnum.Stop
            };
            button.AnchorLeft = button.AnchorRight = 1f;
            button.OffsetLeft = -228; button.OffsetRight = -144;
            button.OffsetTop = 36; button.OffsetBottom = 120;
            screen.AddChild(button);
            // Resolve the current lobby when clicked, even after backing out and reopening the screen.
            var getLobby = AccessTools.Property(screen.GetType(), "Lobby").GetMethod!.CreateDelegate<Func<StartRunLobby>>(screen);
            button.Pressed += () =>
            {
                var current = getLobby();
                if (current == null || current.GameMode != dread || current.NetService.Type == NetGameType.Client ||
                    Lobbies.GetOrCreateValue(current).Locked) return;
                var next = current.Modifiers.Where(m => m is not HardRockSelection).ToList();
                if (next.Count == current.Modifiers.Count) next.Add(ModelDb.Modifier<HardRockSelection>().ToMutable());
                current.SetModifiers(next);
            };
        }
        Paint(button, lobby);
    }

    private static void Paint(TextureButton button, StartRunLobby lobby)
    {
        bool enabled = lobby.Modifiers.Any(m => m is HardRockSelection);
        button.SelfModulate = enabled ? Colors.White : new Color(.44f, .44f, .44f, .90f);
        button.Disabled = lobby.NetService.Type == NetGameType.Client || Lobbies.GetOrCreateValue(lobby).Locked;
        button.FocusMode = button.Disabled ? Control.FocusModeEnum.None : Control.FocusModeEnum.All;
        button.MouseDefaultCursorShape = button.Disabled ? Control.CursorShape.Arrow : Control.CursorShape.PointingHand;
    }

    private static bool Refresh(Control __instance, StartRunLobby ____lobby)
    {
        // Dread's native listener throws for modifiers; consume only the empty/HR-only lobby update.
        if (____lobby.Modifiers.Any(m => m is not HardRockSelection)) return true;
        if (__instance.GetNodeOrNull<TextureButton>(ButtonName) is { } button) Paint(button, ____lobby);
        return false;
    }

    private static void Lock(Control __instance, StartRunLobby ____lobby, ref IReadOnlyList<ModifierModel> modifiers)
    {
        var selection = Lobbies.GetOrCreateValue(____lobby);
        selection.Locked = true;
        // BeginRun carries the host's final snapshot, including for a late joiner.
        selection.Enabled = modifiers.Any(m => m is HardRockSelection);
        if (selection.Enabled) modifiers = modifiers.Where(m => m is not HardRockSelection).ToArray();
        if (__instance.GetNodeOrNull<TextureButton>(ButtonName) is { } button) Paint(button, ____lobby);
    }

    private static void TagPlayers(StartRunLobby __instance, List<Player> __result)
    {
        if (__result.Count > 0 && Lobbies.TryGetValue(__instance, out var selection) && selection.Locked && selection.Enabled)
            StartingPlayers.Add(__result[0], selection);
    }

    private static void Start(RunState __result)
    {
        if (__result.GameMode == dread && __result.Players.Count > 0 && StartingPlayers.Remove(__result.Players[0]))
            saved![__result] = true;
    }
}

