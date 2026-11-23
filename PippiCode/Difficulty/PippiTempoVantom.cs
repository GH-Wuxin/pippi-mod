using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using MegaCrit.Sts2.Core.Bindings.MegaSpine;
using MegaCrit.Sts2.Core.Models.Monsters;
using MegaCrit.Sts2.Core.Nodes.Audio;
using MegaCrit.Sts2.Core.TestSupport;

namespace Pippi.PippiCode.Difficulty;

/// <summary>
/// Vantom's native move cycle controls its persistent Spine weapon track and music.
/// A DT/NC callback may still attack or buff, but cannot advance those native visual phases.
/// </summary>
internal static class PippiTempoVantom
{
    private const int RequiredHooks = 4;
    private static readonly AsyncLocal<bool> IsBonus = new();
    private static readonly HashSet<MethodBase> Patched = [];
    private static bool installSucceeded;
    internal static bool IsInstalled => installSucceeded && Patched.Count == RequiredHooks;

    internal static void Install(Harmony harmony)
    {
        if (IsInstalled)
            return;

        string[] names = ["InkBlotMove", "InkyLanceMove", "DismemberMove", "PrepareMove"];
        try
        {
            foreach (string name in names)
            {
                var method = AccessTools.DeclaredMethod(typeof(Vantom), name);
                if (method == null || AccessTools.AsyncMoveNext(method) is not { } moveNext)
                    continue;

                var patch = name == "DismemberMove" ? nameof(PatchDismember) : nameof(PatchPhaseOnly);
                harmony.Patch(moveNext, transpiler: new HarmonyMethod(typeof(PippiTempoVantom), patch));
            }
            installSucceeded = Patched.Count == RequiredHooks;
            if (!IsInstalled)
                MainFile.Logger.Warn($"DT/NC Vantom bonus disabled: verified only {Patched.Count}/{names.Length} animation phase hooks.");
        }
        catch (Exception exception)
        {
            // Already installed wrappers are inert outside this bonus scope.
            installSucceeded = false;
            MainFile.Logger.Warn($"DT/NC Vantom bonus disabled: animation phase hooks failed: {exception}");
        }
    }

    internal static async Task RunBonus(Func<Task> perform)
    {
        if (!IsInstalled)
            return;

        bool previous = IsBonus.Value;
        IsBonus.Value = true;
        try
        {
            await perform();
        }
        finally
        {
            IsBonus.Value = previous;
        }
    }

    private static IEnumerable<CodeInstruction> PatchPhaseOnly(IEnumerable<CodeInstruction> instructions,
        MethodBase __originalMethod) => Patch(instructions, __originalMethod, guardMusicSeparately: false);

    private static IEnumerable<CodeInstruction> PatchDismember(IEnumerable<CodeInstruction> instructions,
        MethodBase __originalMethod) => Patch(instructions, __originalMethod, guardMusicSeparately: true);

    private static IEnumerable<CodeInstruction> Patch(IEnumerable<CodeInstruction> instructions,
        MethodBase original, bool guardMusicSeparately)
    {
        var code = instructions.ToList();
        var isNotTest = AccessTools.PropertyGetter(typeof(TestMode), nameof(TestMode.IsOff));
        var music = AccessTools.Method(typeof(NRunMusicController), nameof(NRunMusicController.UpdateMusicParameter),
            [typeof(string), typeof(float)]);
        var phaseGuard = AccessTools.DeclaredMethod(typeof(PippiTempoVantom), nameof(ShouldPlayPersistentPhase));
        var musicGuard = AccessTools.DeclaredMethod(typeof(PippiTempoVantom), nameof(UpdateNativeMusic));
        var setTrack = AccessTools.Method(typeof(MegaAnimationState), nameof(MegaAnimationState.SetAnimation),
            [typeof(string), typeof(bool), typeof(int)]);
        var queueTrack = AccessTools.Method(typeof(MegaAnimationState), nameof(MegaAnimationState.AddAnimation),
            [typeof(string), typeof(float), typeof(bool), typeof(int)]);
        if (isNotTest == null || music == null || phaseGuard == null || musicGuard == null ||
            setTrack == null || queueTrack == null)
        {
            Patched.Remove(original);
            return code;
        }

        var phaseCalls = code.Where(op => op.Calls(isNotTest)).ToArray();
        var musicCalls = code.Where(op => op.Calls(music)).ToArray();
        if (phaseCalls.Length != 1 || musicCalls.Length != 1 ||
            code.Count(op => op.Calls(setTrack)) != 1 || code.Count(op => op.Calls(queueTrack)) != 1)
        {
            Patched.Remove(original);
            return code;
        }

        // The phase guard gates Vantom's weapon track/charge-up block in all four
        // moves. Dismember updates music outside that block; the others do not.
        phaseCalls[0].opcode = OpCodes.Call;
        phaseCalls[0].operand = phaseGuard;
        if (guardMusicSeparately)
        {
            musicCalls[0].opcode = OpCodes.Call;
            musicCalls[0].operand = musicGuard;
        }
        Patched.Add(original);
        return code;
    }

    private static bool ShouldPlayPersistentPhase() => TestMode.IsOff && !IsBonus.Value;

    private static void UpdateNativeMusic(NRunMusicController music, string label, float index)
    {
        if (!IsBonus.Value)
            music.UpdateMusicParameter(label, index);
    }
}
