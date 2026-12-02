using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.CompilerServices;
using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Monsters;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Runs;
using Pippi.PippiCode.Powers;

namespace Pippi.PippiCode.Difficulty;

internal static class HardRockCombat
{
    private sealed record SpawnHealth(int Original, int Adjusted);
    private static readonly ConditionalWeakTable<Creature, SpawnHealth> SpawnRolls = new();
    private static readonly ConditionalWeakTable<PowerModel, object> AdjustedCaps = new();
    private const int MaxHealth = 999_999_999;

    internal static void Install(Harmony harmony)
    {
        harmony.Patch(AccessTools.Method(typeof(CombatState), nameof(CombatState.CreateCreature)), postfix: Own(nameof(OnSpawn)));
        harmony.Patch(AccessTools.Method(typeof(Creature), nameof(Creature.AfterAddedToRoom)), postfix: Own(nameof(OnEnteredRoom)));
        harmony.Patch(AccessTools.Method(typeof(Creature), nameof(Creature.SetUniqueMonsterHpValue)), transpiler: Own(nameof(KeepNativeRolls)));
        PatchPhase(typeof(TestSubject), "Revive", nameof(ScalePhaseHealth));
        PatchPhase(typeof(ToughEgg), "Hatch", nameof(ScalePhaseHealth));

        // Segments pick distinct even HP after spawning, comparing with the other segments through a LINQ predicate.
        var segment = typeof(DecimillipedeSegment);
        PatchPhase(segment, nameof(MonsterModel.AfterAddedToRoom), nameof(SegmentHealth));
        foreach (var type in segment.GetNestedTypes(BindingFlags.NonPublic))
            foreach (var method in AccessTools.GetDeclaredMethods(type).Where(m => m.Name.StartsWith("<AfterAddedToRoom>") && m.ReturnType == typeof(bool)))
                harmony.Patch(method, transpiler: Own(nameof(SegmentHealth)));

        void PatchPhase(Type monster, string method, string patch)
        {
            var source = AccessTools.DeclaredMethod(monster, method);
            if (source != null && AccessTools.AsyncMoveNext(source) is { } move)
                harmony.Patch(move, transpiler: Own(patch));
        }
    }

    private static HarmonyMethod Own(string name) => new(typeof(HardRockCombat), name);
    private static MethodInfo Method(string name) => AccessTools.Method(typeof(HardRockCombat), name);

    private static decimal HealthFactor(IRunState run)
    {
        // This is the same history the game uses for TotalFloor, including the current map point.
        var history = run.MapPointHistory;
        var whitecar = PippiChallengeModes.Whitecar(run);
        decimal factor = 1m;
        for (int act = 0; act < Math.Min(history.Count, 3); act++)
        {
            var growth = PippiChallengeSchedule.GrowthPerFloor(act, whitecar);
            for (int floor = 0; floor < history[act].Count; floor++)
            {
                factor *= growth;
                if (factor >= MaxHealth) return MaxHealth;
            }
        }
        return factor;
    }

    private static int ScaleHealth(decimal amount, decimal factor) =>
        (int)Math.Clamp(decimal.Round(amount * factor, MidpointRounding.AwayFromZero), 0m, MaxHealth);

    private static int RecordHealth(Creature creature, int original, decimal factor)
    {
        int adjusted = ScaleHealth(original, factor);
        SpawnRolls.AddOrUpdate(creature, new(original, adjusted));
        return adjusted;
    }

    private static void OnSpawn(CombatState __instance, Creature __result)
    {
        if (!__result.IsEnemy || !HardRockLobby.Active(__instance.RunState) || SpawnRolls.TryGetValue(__result, out _)) return;
        decimal factor = HealthFactor(__instance.RunState);
        int current = ScaleHealth(__result.CurrentHp, factor);
        __result.SetMaxHpInternal(RecordHealth(__result, __result.MaxHp, factor));
        __result.SetCurrentHpInternal(current);
    }

    private static void OnEnteredRoom(Creature __instance, ref Task __result)
    {
        if (__instance.IsEnemy && HardRockLobby.Active(__instance.CombatState?.RunState))
            __result = GiveHardRockAfterEntry(__result, __instance);
    }

    private static async Task GiveHardRockAfterEntry(Task entry, Creature enemy)
    {
        await entry;
        PowerModel? cap = enemy.Monster switch
        {
            SkulkingColony => enemy.GetPower<HardenedShellPower>(),
            Exoskeleton => enemy.GetPower<HardToKillPower>(),
            _ => null
        };
        if (cap != null && SpawnRolls.TryGetValue(enemy, out var health) && health.Original > 0 &&
            !AdjustedCaps.TryGetValue(cap, out _))
        {
            AdjustedCaps.Add(cap, new object());
            cap.SetAmount((int)Math.Min(MaxHealth, Math.Ceiling((decimal)cap.Amount * health.Adjusted / health.Original)),
                silent: true);
        }
        if (enemy.IsAlive && !enemy.HasPower<HardRockPower>() &&
            !Act4.BanchoCombat.Suppresses(enemy.CombatState, Act4.BanchoMod.Hr))
            await PowerCmd.Apply<HardRockPower>(new ThrowingPlayerChoiceContext(), enemy, 1, enemy, null, silent: true);
    }

    private static int NativeHealth(Creature c) => SpawnRolls.TryGetValue(c, out var roll)
        ? roll.Original + (c.MaxHp - roll.Adjusted) : c.MaxHp;

    private static IEnumerable<int> SelectRolledHealth(IEnumerable<Creature> group, Func<Creature, int> nativeSelector) =>
        group.Select(c => SpawnRolls.TryGetValue(c, out _) ? NativeHealth(c) : nativeSelector(c));

    private static IEnumerable<CodeInstruction> KeepNativeRolls(IEnumerable<CodeInstruction> code)
    {
        foreach (var op in code)
        {
            if (op.operand is MethodInfo m && m.DeclaringType == typeof(Enumerable) && m.Name == nameof(Enumerable.Select) &&
                m.ReturnType == typeof(IEnumerable<int>) && m.GetParameters()[1].ParameterType == typeof(Func<Creature, int>))
                op.operand = Method(nameof(SelectRolledHealth));
            yield return op;
        }
    }

    internal static decimal PhaseHealth(decimal native, MonsterModel monster)
    {
        var creature = monster.Creature;
        return creature.CombatState is { } state && creature.IsEnemy && HardRockLobby.Active(state.RunState)
            ? RecordHealth(creature, (int)native, HealthFactor(state.RunState)) : native;
    }

    private static IEnumerable<CodeInstruction> ScalePhaseHealth(IEnumerable<CodeInstruction> code, MethodBase original)
    {
        // Scale the native phase roll once, so both the new maximum and the refill use exactly the same amount.
        var owner = AccessTools.Field(original.DeclaringType, "<>4__this");
        foreach (var op in code)
        {
            yield return op;
            if (op.Calls(AccessTools.Method(typeof(Creature), nameof(Creature.ScaleHpForMultiplayer))))
            {
                yield return new CodeInstruction(OpCodes.Ldarg_0);
                yield return new CodeInstruction(OpCodes.Ldfld, owner);
                yield return new CodeInstruction(OpCodes.Call, Method(nameof(PhaseHealth)));
            }
        }
    }

    private static Task SetSegmentHealth(Creature creature, decimal amount) =>
        CreatureCmd.SetMaxAndCurrentHp(creature, PhaseHealth(amount, creature.Monster!));

    private static IEnumerable<CodeInstruction> SegmentHealth(IEnumerable<CodeInstruction> code)
    {
        foreach (var op in code)
        {
            if (op.Calls(AccessTools.PropertyGetter(typeof(Creature), nameof(Creature.MaxHp))))
            {
                op.opcode = OpCodes.Call;
                op.operand = Method(nameof(NativeHealth));
            }
            else if (op.Calls(AccessTools.Method(typeof(CreatureCmd), nameof(CreatureCmd.SetMaxAndCurrentHp))))
                op.operand = Method(nameof(SetSegmentHealth));
            yield return op;
        }
    }
}

