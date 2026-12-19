using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Monsters;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Random;
using Pippi.PippiCode.Powers;
using Pippi.PippiCode.Act4;
using Pippi.PippiCode.Monsters;

namespace Pippi.PippiCode.Difficulty;

internal static class PippiTempoCombat
{
    internal sealed record AdaptedMove(IReadOnlyList<AbstractIntent> Intents, Func<IReadOnlyList<Creature>, Task> Perform);
    internal readonly record struct BonusMove(MoveState Move, AdaptedMove Adaptation);
    private readonly record struct ExtraMove(MoveState Native, BonusMove Bonus, ICombatState Combat);
    private sealed class BonusAnimation(Creature actor)
    {
        internal readonly Creature Actor = actor;
        internal bool Played;
        internal bool Active = true;
    }

    private static readonly AsyncLocal<BonusAnimation?> AnimatingBonus = new();
    private static readonly Dictionary<Type, Func<MonsterModel, MoveState, MoveState, AdaptedMove?>> Adapters = new();
    private static bool installed;
    private static bool previewVerified;
    private static FieldInfo? perform;
    private static MethodInfo? setPerforming;

    internal static void Install(Harmony harmony)
    {
        if (installed) return;
        perform = AccessTools.Field(typeof(MoveState), "_onPerform");
        setPerforming = AccessTools.PropertySetter(typeof(MonsterModel), nameof(MonsterModel.IsPerformingMove));
        var preview = AccessTools.Method(typeof(NCreature), "UpdateIntent");
        if (preview != null)
            harmony.Patch(preview, transpiler: Own(nameof(ShowBothIntents)));
        var move = AccessTools.Method(typeof(MonsterModel), nameof(MonsterModel.PerformMove));
        var trigger = AccessTools.Method(typeof(CreatureCmd), nameof(CreatureCmd.TriggerAnim),
            [typeof(Creature), typeof(string), typeof(float)]);
        if (perform?.FieldType != typeof(Func<IReadOnlyList<Creature>, Task>) ||
            setPerforming == null || preview == null || move == null || trigger == null ||
            trigger.ReturnType != typeof(Task))
        {
            MainFile.Logger.Warn("DT/NC disabled: native monster move or intent display API changed.");
            return;
        }
        PippiTempoNativePools.Register();
        PippiTempoEarlyMoves.Register();
        PippiTempoLateMoves.Register();
        PippiTempoSpecialMoves.Register(harmony);
        RegisterAdapter<Ppy>((ppy, native, candidate) => ppy.TempoMove(native, candidate));
        RegisterAdapterVariant<DecimillipedeSegment, DecimillipedeSegmentFront>();
        RegisterAdapterVariant<DecimillipedeSegment, DecimillipedeSegmentMiddle>();
        RegisterAdapterVariant<DecimillipedeSegment, DecimillipedeSegmentBack>();
        PippiTempoBossMoves.Register(harmony);
        PippiTempoVantom.Install(harmony);
        if (PippiTempoVantom.IsInstalled)
            RegisterAdapter<Vantom>((_, native, candidate) =>
                IsVantomMove(native) && IsVantomMove(candidate) && NativeAction(candidate) is { } action
                    ? new AdaptedMove(candidate.Intents, targets => PippiTempoVantom.RunBonus(() => action(targets)))
                    : null);
        harmony.Patch(trigger, prefix: Own(nameof(OneBonusAnimation)));
        if (!previewVerified)
        {
            MainFile.Logger.Warn("DT/NC disabled: no native intent display callsite was found.");
            return;
        }
        harmony.Patch(move, prefix: Own(nameof(Capture)), postfix: Own(nameof(Execute)));
        installed = true;
    }

    internal static bool IndicatorsAvailable => installed;

    private static HarmonyMethod Own(string member) => new(typeof(PippiTempoCombat), member);

    private static bool IsRepeatable(MoveState move) =>
        !move.MustPerformOnceBeforeTransitioning && move.Intents.Count > 0 &&
        move.Intents.All(i => i.IntentType is IntentType.Attack or IntentType.Buff or IntentType.Debuff
            or IntentType.DebuffStrong or IntentType.Defend or IntentType.Heal or IntentType.StatusCard
            or IntentType.CardDebuff);

    internal static Func<IReadOnlyList<Creature>, Task>? NativeAction(MoveState move) =>
        perform?.GetValue(move) as Func<IReadOnlyList<Creature>, Task>;

    internal static void RegisterAdapter<T>(Func<T, MoveState, MoveState, AdaptedMove?> tryBind)
        where T : MonsterModel
    {
        if (!Adapters.TryAdd(typeof(T), (monster, native, candidate) => tryBind((T)monster, native, candidate)))
            MainFile.Logger.Warn($"DT/NC ignored duplicate adapter for {typeof(T).Name}.");
    }

    internal static void RegisterNativePool<T>(params string[] stateIds) where T : MonsterModel =>
        RegisterNativePool<T>(true, stateIds);

    internal static void RegisterNativePool<T>(bool allowSame, params string[] stateIds) where T : MonsterModel
        => RegisterNativePool<T>([], allowSame, stateIds);

    // Source-only states can finish normally and anchor a safe, same-phase bonus,
    // but are never candidates themselves (for example one-shot opening rituals).
    internal static void RegisterNativePool<T>(string[] sourceOnly, bool allowSame, params string[] stateIds)
        where T : MonsterModel
    {
        var allowed = stateIds.ToHashSet(StringComparer.Ordinal);
        var anchors = sourceOnly.ToHashSet(StringComparer.Ordinal);
        RegisterAdapter<T>((_, native, candidate) =>
            (allowed.Contains(native.Id) || anchors.Contains(native.Id)) && allowed.Contains(candidate.Id) &&
            (allowSame || candidate.Id != native.Id) && NativeAction(candidate) is { } action
                ? new AdaptedMove(candidate.Intents, action)
                : null);
    }

    private static void RegisterAdapterVariant<TBase, TVariant>()
        where TBase : MonsterModel
        where TVariant : TBase
    {
        if (Adapters.TryGetValue(typeof(TBase), out var bind))
            RegisterAdapter<TVariant>((monster, native, candidate) => bind(monster, native, candidate));
    }

    private static bool IsVantomMove(MoveState move) =>
        move.Id is "INK_BLOT_MOVE" or "INKY_LANCE_MOVE" or "DISMEMBER_MOVE" or "PREPARE_MOVE";

    // A verified native delegate may animate its separate background rig before calling
    // the harmless creature trigger. Count that as this actor's single bonus animation.
    internal static void UseExternalBonusAnimation(Creature actor)
    {
        if (AnimatingBonus.Value is { Active: true } bonus && ReferenceEquals(bonus.Actor, actor))
            bonus.Played = true;
    }

    private static bool OneBonusAnimation(Creature __0, string __1, ref Task __result)
    {
        // Preserve reactions and returns to idle, including the actor taking retaliatory damage.
        // Another creature or a native move outside this bonus is never affected.
        if (AnimatingBonus.Value is not { Active: true } bonus || !ReferenceEquals(bonus.Actor, __0) ||
            __1 is "Dead" or "Hit" or "Idle")
            return true;

        if (!bonus.Played)
        {
            bonus.Played = true;
            return true;
        }

        __result = Task.CompletedTask;
        return false;
    }

    private static bool CannotAct(MoveState move) =>
        move.Intents.Any(i => i.IntentType is IntentType.Stun or IntentType.Sleep or IntentType.Escape);

    private static BonusMove? Pick(Creature enemy, MoveState native, bool preview = false)
    {
        if (!installed || !previewVerified || enemy.CombatState is not { } combat ||
            !PippiChallengeModes.ExtraIntent(combat.RunState, combat.RoundNumber) ||
            (!PippiChallengeModes.Nightcore(combat.RunState) && BanchoCombat.Suppresses(combat, BanchoMod.Dt)) ||
            enemy.Monster is not { } monster ||
            // Real enemies only; the three timed practice targets intentionally never attack.
            monster is BattleFriendV1 or BattleFriendV2 or BattleFriendV3 ||
            !enemy.IsEnemy || enemy.IsDead || CannotAct(native) ||
            // OnSideSwitch clears the flag before enemies act. The opening NC
            // preview must include that attack. A summon arriving during the
            // enemy turn still skips its turn, and execution keeps the native gate.
            (monster.SpawnedThisTurn && !(preview && combat.CurrentSide == CombatSide.Player)) ||
            monster.MoveStateMachine is not { } machine ||
            !Adapters.TryGetValue(monster.GetType(), out var tryBind)) return null;

        // Derive a separate roll from shared combat identifiers. Previewing the intent must
        // not advance game RNG or differ between host, client, and replay.
        ulong seed = unchecked((ulong)combat.RunState.Rng.Seed
            ^ ((ulong)combat.RunState.TotalFloor * 11400714819323198485UL)
            ^ ((ulong)(uint)combat.RoundNumber * 14029467366897019727UL)
            ^ ((ulong)(enemy.CombatId ?? 0U) * 1609587929392839161UL));
        var rng = new Rng(seed, "PippiTempoIntent");
        if (monster is Ppy { Whitecar: true, Phase: 3 } ppy)
            return ppy.FinalBonus(rng.NextInt(5));

        var candidates = new List<BonusMove>();
        foreach (var candidate in machine.States.Values.OfType<MoveState>()
            .Where(IsRepeatable).OrderBy(m => m.Id, StringComparer.Ordinal))
        {
            if (tryBind(monster, native, candidate) is { Intents.Count: > 0 } adaptation)
                candidates.Add(new BonusMove(candidate, adaptation));
        }
        if (candidates.Count == 0) return null;

        return candidates[rng.NextInt(candidates.Count)];
    }

    private static void Capture(MonsterModel __instance, out ExtraMove? __state)
    {
        var enemy = __instance.Creature;
        var native = __instance.NextMove;
        __state = enemy.CombatState is { } combat && Pick(enemy, native) is { } bonus
            ? new ExtraMove(native, bonus, combat) : null;
    }

    private static void Execute(MonsterModel __instance, ExtraMove? __state, ref Task __result)
    {
        if (__state is { } extra) __result = CompleteBeforeTurnEnds(__result, __instance, extra);
    }

    private static async Task CompleteBeforeTurnEnds(Task normal, MonsterModel monster, ExtraMove extra)
    {
        await normal;
        var enemy = monster.Creature;
        var combat = extra.Combat;
        if (monster is RhythmMonster { SkipBonus: true } || enemy.IsDead || !ReferenceEquals(combat, enemy.CombatState) ||
            !combat.Enemies.Contains(enemy) ||
            !ReferenceEquals(monster.NextMove, extra.Native) ||
            !combat.PlayerCreatures.Any(c => c.IsAlive))
            return;

        // Execute the extra effect without rolling, leaving, entering, or marking an AI state.
        // A subsequent scheduled move must still take its normal place in the state machine.
        setPerforming!.Invoke(monster, [true]);
        var previous = AnimatingBonus.Value;
        var animation = new BonusAnimation(enemy);
        AnimatingBonus.Value = animation;
        try
        {
            var targets = combat.PlayerCreatures;
            if (enemy.GetPower<NightcoreChallengePower>() is { } nightcore)
                nightcore.Signal();
            else
                enemy.GetPower<DoubleTimeChallengePower>()?.Signal();
            await extra.Bonus.Adaptation.Perform(targets);
            CombatManager.Instance.History.MonsterPerformedMove(combat, monster, extra.Bonus.Move, targets);
        }
        finally
        {
            animation.Active = false;
            AnimatingBonus.Value = previous;
            setPerforming.Invoke(monster, [false]);
        }
    }

    private static IReadOnlyList<AbstractIntent> Preview(MoveState move, NCreature node) =>
        ForecastFor(move,node.Entity);

    internal static IReadOnlyList<AbstractIntent> ForecastFor(MoveState move, Creature actor)
    {
        move = MainMenuAim.Display(actor,move);
        var extra = Pick(actor, move, preview: true);
        if (FlashlightDisplay.MaskIntent(actor))
            return FlashlightDisplay.UnknownActions(extra.HasValue);
        var main = actor.Monster is HungryPlatter { HasFruit: false } && move.Id == "CATCH_MOVE"
            ? move.Intents.Where(i => i is not BuffIntent).ToArray()
            : actor.Monster is RhythmMonster rhythm ? rhythm.DisplayIntents(move) : move.Intents;
        main = MainMenuAim.Preview(actor,move,main);
        if (MainMenuAim.PreviewKill(actor)) return main;
        return extra is { } bonus
            ? main.Concat(bonus.Adaptation.Intents.Select(i => TempoForecast.Next(actor,move,bonus.Move,i))).ToArray()
            : main;
    }

    private static IEnumerable<CodeInstruction> ShowBothIntents(IEnumerable<CodeInstruction> body)
    {
        var getter = AccessTools.PropertyGetter(typeof(MoveState), nameof(MoveState.Intents));
        var preview = AccessTools.Method(typeof(PippiTempoCombat), nameof(Preview));
        var instructions = body.ToArray();
        previewVerified = getter != null && preview != null && instructions.Any(op => op.Calls(getter));
        foreach (var op in instructions)
        {
            if (!previewVerified || !op.Calls(getter))
            {
                yield return op;
                continue;
            }
            // The native stack holds the MoveState. Keep all branches and exception edges.
            var node = new CodeInstruction(OpCodes.Ldarg_0);
            node.labels.AddRange(op.labels);
            node.blocks.AddRange(op.blocks);
            yield return node;
            yield return new CodeInstruction(OpCodes.Call, preview);
        }
    }
}
