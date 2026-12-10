using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.CompilerServices;
using HarmonyLib;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Commands.Builders;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.Runs;

namespace Pippi.PippiCode.Difficulty;

// Bind to a specific move and a typed command argument. This preserves the native
// AI, animations, turn ordering and all other amounts in the same async method.
internal static partial class WhitecarRules
{
    internal static bool Active => PippiChallengeModes.Whitecar(RunManager.Instance.DebugOnlyGetState());
    private static volatile bool bindingsInstalled;
    private static volatile bool bindingLost;
    internal static bool Available => bindingsInstalled && !bindingLost;

    private const string Moves = "GenerateMoveStateMachine";
    private const string Entry = "AfterAddedToRoom";
    private static readonly Dictionary<MethodBase, Func<int, int>> Stats = [];
    private static readonly Dictionary<MethodBase, List<Edit>> Edits = [];
    private static readonly List<Func<int, int>> Changes = [];
    private sealed record Edit(Func<MethodBase, bool> Match, string? Argument, int Change, MethodInfo? Replacement, int Count);
    private static HarmonyMethod Own(string name) => new(typeof(WhitecarRules), name);
    private static MethodInfo Method(string name) => AccessTools.DeclaredMethod(typeof(WhitecarRules), name);
    private static MethodInfo Body(Type type, string name)
    {
        var m = AccessTools.DeclaredMethod(type, name) ?? throw new MissingMethodException(type.Name, name);
        return m.GetCustomAttribute<AsyncStateMachineAttribute>() is null ? m : AccessTools.AsyncMoveNext(m);
    }

    internal static void Install()
    {
        var harmony = new Harmony(MainFile.ModId + ".Whitecar");
        try
        {
            Monsters(harmony);
            MonsterPowers(harmony);
            Dominions();
            foreach (var method in Stats.Keys) harmony.Patch(method, postfix: Own(nameof(ChangeStat)));
            foreach (var method in Edits.Keys)
            {
                var transpiler = Own(nameof(Rewrite));
                transpiler.priority = Priority.Last;
                harmony.Patch(method, transpiler: transpiler);
            }
            bindingsInstalled = true;
        }
        catch (Exception error)
        {
            MainFile.Logger.Warn($"Whitecar disabled: could not install native bindings: {error}");
            try { harmony.UnpatchAll(harmony.Id); }
            catch (Exception cleanup) { MainFile.Logger.Warn($"Whitecar binding cleanup was interrupted: {cleanup}"); }
        }
    }

    private static void Stat<T>(string property, Func<int, int> change) =>
        Stats.Add(AccessTools.PropertyGetter(typeof(T), property) ?? throw new MissingMemberException(typeof(T).Name, property), change);
    private static void ChangeStat(MethodBase __originalMethod, ref int __result)
    {
        if (Active) __result = Stats[__originalMethod](__result);
    }

    private static void Bind<T>(string method, Func<MethodBase, bool> match, string? argument = null,
        Func<int, int>? change = null, string? replacement = null, int count = 1)
    {
        var body = Body(typeof(T), method);
        if (!Edits.TryGetValue(body, out var edits)) Edits[body] = edits = [];
        edits.Add(new(match, argument, Changes.Count, replacement == null ? null : Method(replacement), count));
        if (change != null) Changes.Add(change);
    }

    private static void Apply<T, TPower>(string move, Func<int, int> change) =>
        Bind<T>(move, m => m.DeclaringType == typeof(PowerCmd) && m.Name == nameof(PowerCmd.Apply) &&
            m.IsGenericMethod && m.GetGenericArguments()[0] == typeof(TPower), "amount", change);

    private static void AppliedInstance<T>(string move, Func<int, int> change) =>
        Bind<T>(move, m => m.DeclaringType == typeof(PowerCmd) && m.Name == nameof(PowerCmd.Apply) &&
            !m.IsGenericMethod, "amount", change);

    private static void Hits<T>(string move, int hits, int previews = 1) => Hits<T>(move, _ => hits, previews);
    private static void Hits<T>(string move, Func<int, int> hits, int previews = 1)
    {
        Bind<T>(Moves, m => m is ConstructorInfo && m.DeclaringType == typeof(MultiAttackIntent), "repeat", hits, count: previews);
        Bind<T>(move, m => m.DeclaringType == typeof(AttackCommand) && m.Name == nameof(AttackCommand.WithHitCount), "#0", hits);
    }

    private static void Status<T>(int count) =>
        Bind<T>(Moves, m => m is ConstructorInfo && m.DeclaringType == typeof(StatusIntent), "#0", _ => count);

    private static int AdjustInt(int value, int index) => Active ? Changes[index](value) : value;
    private static decimal AdjustDecimal(decimal value, int index) => Active ? Changes[index]((int)value) : value;

    private static IEnumerable<CodeInstruction> Rewrite(IEnumerable<CodeInstruction> instructions, ILGenerator generator, MethodBase original)
    {
        var code = instructions.ToList();
        var edits = Edits[original];
        // Validate the complete body after other normal-priority rewriters before touching any IL.
        // A later mod can recompose the method again; never throw into that mod's initializer.
        foreach (var edit in edits)
        {
            var sites = code.Where(op => op.operand is MethodBase call && edit.Match(call)).ToArray();
            if (sites.Length != edit.Count || (edit.Replacement == null && sites.Any(op =>
                    ArgumentIndex((MethodBase)op.operand, edit) < 0)))
            {
                bindingLost = true;
                MainFile.Logger.Warn($"Whitecar disabled: {original.DeclaringType}.{original.Name} binding expected {edit.Count}, found {sites.Length} compatible calls.");
                return code;
            }
        }

        var output = new List<CodeInstruction>();
        foreach (var op in code)
        {
            if (op.operand is MethodBase call)
            {
                foreach (var edit in edits)
                {
                    if (!edit.Match(call)) continue;
                    if (edit.Replacement != null)
                    {
                        op.opcode = OpCodes.Call;
                        op.operand = edit.Replacement;
                        continue;
                    }
                    var args = call.GetParameters();
                    int index = ArgumentIndex(call, edit);
                    var rest = args.Skip(index + 1).Select(p => generator.DeclareLocal(p.ParameterType)).ToArray();
                    var insert = new List<CodeInstruction>();
                    foreach (var local in rest.Reverse()) insert.Add(new(OpCodes.Stloc, local));
                    insert.Add(new(OpCodes.Ldc_I4, edit.Change));
                    insert.Add(new(OpCodes.Call, Method(args[index].ParameterType == typeof(int) ? nameof(AdjustInt) : nameof(AdjustDecimal))));
                    foreach (var local in rest) insert.Add(new(OpCodes.Ldloc, local));
                    insert[0].MoveLabelsFrom(op).MoveBlocksFrom(op);
                    output.AddRange(insert);
                }
            }
            output.Add(op);
        }
        return output;
    }

    private static int ArgumentIndex(MethodBase call, Edit edit)
    {
        var args = call.GetParameters();
        int index = edit.Argument == "#0" ? 0 : Array.FindIndex(args, p => p.Name == edit.Argument);
        return index >= 0 && index < args.Length &&
            (args[index].ParameterType == typeof(int) || args[index].ParameterType == typeof(decimal)) ? index : -1;
    }
}
