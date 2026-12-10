using BaseLib.Utils;
using HarmonyLib;
using System.Reflection.Emit;
using System.Runtime.CompilerServices;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Events;
using MegaCrit.Sts2.Core.Runs;

namespace Pippi.PippiCode.Difficulty;

[Flags]
internal enum ChallengeMode
{
    None = 0,
    Hidden = 1,
    DoubleTime = 2,
    Nightcore = 4,
    Flashlight = 8,
    SuddenDeath = 16,
    Perfect = 32,
    Whitecar = 64,
}

internal static class PippiChallengeModes
{
    private const ChallengeMode OneLife = ChallengeMode.SuddenDeath | ChallengeMode.Perfect;
    private static SavedSpireField<IRunState, int>? saved;
    private static IRunState? Current => RunManager.Instance.DebugOnlyGetState();

    internal static bool IsHidden => Hidden(Current);
    internal static bool IsFlashlight => Flashlight(Current);
    internal static bool IsOneHp => OneHp(Current);
    internal static bool IsPerfect => Perfect(Current);

    internal static bool Whitecar(IRunState? run) => WhitecarRules.Available && Has(run, ChallengeMode.Whitecar);
    internal static bool Hidden(IRunState? run) => HiddenCombat.Available && Has(run, ChallengeMode.Hidden);
    internal static ChallengeMode Available(ChallengeMode modes)
    {
        if (!HiddenCombat.Available) modes &= ~ChallengeMode.Hidden;
        if (!WhitecarRules.Available) modes &= ~ChallengeMode.Whitecar;
        return modes;
    }

    internal static bool Flashlight(IRunState? run) => Has(run, ChallengeMode.Flashlight);
    internal static bool OneHp(IRunState? run) => Has(run, OneLife);
    internal static bool Perfect(IRunState? run) => Has(run, ChallengeMode.Perfect);

    internal static bool Nightcore(IRunState? run) => Has(run, ChallengeMode.Nightcore);
    internal static bool DoubleTime(IRunState? run) => Has(run, ChallengeMode.DoubleTime);

    internal static bool ExtraIntent(IRunState? run, int round) =>
        Nightcore(run) ? PippiChallengeSchedule.Nightcore(round, Whitecar(run))
        : DoubleTime(run) && PippiChallengeSchedule.DoubleTime(round, Whitecar(run));

    private static bool Has(IRunState? run, ChallengeMode modes) =>
        run != null && saved != null && (((ChallengeMode)saved[run]) & modes) != 0;

    internal static void Install(Harmony harmony)
    {
        saved = new(() => 0, "ChallengeModesV1");
        harmony.Patch(AccessTools.Method(typeof(Creature), nameof(Creature.SetMaxHpInternal)),
            prefix: new HarmonyMethod(typeof(PippiChallengeModes), nameof(CapPlayerMaxHp)));
        InstallNeowOpeningHeal(harmony);
    }

    private static void InstallNeowOpeningHeal(Harmony harmony)
    {
        try
        {
            var beforeEvent = AccessTools.DeclaredMethod(typeof(AncientEventModel), "BeforeEventStarted", [typeof(bool)]);
            var stateMachine = beforeEvent == null ? null : Attribute.GetCustomAttribute(
                beforeEvent, typeof(AsyncStateMachineAttribute)) as AsyncStateMachineAttribute;
            var moveNext = stateMachine == null ? null : AccessTools.DeclaredMethod(stateMachine.StateMachineType, "MoveNext");
            if (moveNext == null)
            {
                Log.Warn("[Pippi] Neow opening heal fix skipped: native async method not found.");
                return;
            }
            harmony.Patch(moveNext, transpiler: new HarmonyMethod(typeof(PippiChallengeModes), nameof(PatchNeowOpeningHeal)));
        }
        catch (Exception exception)
        {
            Log.Warn($"[Pippi] Neow opening heal fix could not be installed: {exception}");
        }
    }

    private static IEnumerable<CodeInstruction> PatchNeowOpeningHeal(
        IEnumerable<CodeInstruction> instructions, System.Reflection.MethodBase __originalMethod)
    {
        var code = instructions.ToList();
        var heal = AccessTools.DeclaredMethod(typeof(CreatureCmd), nameof(CreatureCmd.Heal),
            [typeof(Creature), typeof(decimal), typeof(bool)]);
        var wrapper = AccessTools.DeclaredMethod(typeof(PippiChallengeModes), nameof(NeowOpeningHeal));
        var owner = __originalMethod.DeclaringType == null ? null :
            AccessTools.DeclaredField(__originalMethod.DeclaringType, "<>4__this");
        var matches = heal == null ? [] : code.Select((instruction, index) => (instruction, index))
            .Where(entry => entry.instruction.opcode == OpCodes.Call && Equals(entry.instruction.operand, heal))
            .Select(entry => entry.index).ToArray();
        if (matches.Length != 1 || owner?.FieldType != typeof(AncientEventModel) || wrapper == null ||
            code[matches[0]].blocks.Count != 0)
        {
            Log.Warn($"[Pippi] Neow opening heal fix skipped: expected a single compatible native call, found {matches.Length}.");
            return code;
        }

        int at = matches[0];
        var loadState = new CodeInstruction(OpCodes.Ldarg_0);
        loadState.labels.AddRange(code[at].labels);
        code[at].labels.Clear();
        code[at].operand = wrapper;
        code.Insert(at, loadState);
        code.Insert(at + 1, new CodeInstruction(OpCodes.Ldfld, owner));
        return code;
    }

    private static Task NeowOpeningHeal(Creature creature, decimal amount, bool playAnim, AncientEventModel ancient)
    {
        // Act-one ancients set CurrentHp to 0 before calling this native heal.
        // At 1 max HP, Weary Traveler's 0.8 HP truncates back to 0. Only this callsite
        // gets the minimum, never normal healing, damage or a real combat death.
        if (ancient is (Neow or Ancients.ManiMari) && creature.MaxHp == 1 && creature.CurrentHp == 0 && amount is > 0m and < 1m &&
            creature.Player is { } player && OneHp(player.RunState))
        {
            amount = 1m;
        }
        return CreatureCmd.Heal(creature, amount, playAnim);
    }

    internal static void Start(RunState run, ChallengeMode modes)
    {
        if (modes == ChallengeMode.None || saved == null) return;
        saved[run] = (int)modes;
        if ((modes & OneLife) == 0) return;
        foreach (var player in run.Players)
        {
            var creature = player.Creature;
            creature.SetMaxHpInternal(1);
            if (creature.CurrentHp > 1) creature.SetCurrentHpInternal(1);
        }
    }

    private static void CapPlayerMaxHp(Creature __instance, ref decimal __0)
    {
        if (__0 > 1m && __instance.Player is { } player && OneHp(player.RunState)) __0 = 1;
    }
}
