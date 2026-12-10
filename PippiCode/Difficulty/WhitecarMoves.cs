using System.Reflection;
using System.Reflection.Emit;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Commands.Builders;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Cards;
using MegaCrit.Sts2.Core.Models.Encounters;
using MegaCrit.Sts2.Core.Models.Monsters;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.ValueProps;

namespace Pippi.PippiCode.Difficulty;

internal static partial class WhitecarRules
{
    private static readonly Dictionary<MethodBase, Func<MonsterModel, Task>> FollowUps = [];
    private static void After<T>(Harmony harmony, string move, Func<MonsterModel, Task> followUp)
    {
        var method = AccessTools.DeclaredMethod(typeof(T), move);
        FollowUps.Add(method, followUp);
        harmony.Patch(method, postfix: Own(nameof(AfterMove)));
    }

    private static void AfterMove(MonsterModel __instance, MethodBase __originalMethod, ref Task __result)
    {
        if (Active) __result = Complete(__result, __instance, FollowUps[__originalMethod]);
        static async Task Complete(Task native, MonsterModel monster, Func<MonsterModel, Task> next)
        {
            await native;
            if (monster.Creature.IsAlive) await next(monster);
        }
    }

    private static Task Grant<T>(MonsterModel m, int amount) where T : PowerModel =>
        PowerCmd.Apply<T>(new ThrowingPlayerChoiceContext(), m.Creature, amount, m.Creature, null);

    internal static Task PlowRitual(MonsterModel m) =>
        Active && m.Creature.HasPower<PlowPower>() ? Grant<RitualPower>(m, 1) : Task.CompletedTask;

    private static Task SubjectPhase(MonsterModel m) => HiddenCombat.IsThirdForm(m.Creature)
        ? m.Creature.HasPower<PainfulStabsPower>() ? Task.CompletedTask : Grant<PainfulStabsPower>(m, 1)
        : Grant<RitualPower>(m, 2);

    private static Task KeepStabs(Creature c) => Active ? Task.CompletedTask : PowerCmd.Remove<PainfulStabsPower>(c);

    private static IEnumerable<Creature> Others(Creature self) =>
        self.CombatState!.GetTeammatesOf(self).Where(c => c != self && c.IsAlive).ToArray();

    private static void Block<T>(string move, Func<int, int> change) =>
        Bind<T>(move, m => m.Name == nameof(CreatureCmd.GainBlock), "amount", change);
    private static void ShareBlock<T>(string move) =>
        Bind<T>(move, m => m.Name == nameof(CreatureCmd.GainBlock), replacement: nameof(GroupBlock));
    private static async Task<decimal> GroupBlock(Creature self, decimal amount, ValueProp props, CardPlay? play, bool fast)
    {
        var gained = await CreatureCmd.GainBlock(self, amount, props, play, fast);
        if (Active && self.IsAlive)
            foreach (var ally in Others(self))
                await CreatureCmd.GainBlock(ally, amount, props, play, fast);
        return gained;
    }

    private static void ShareStrength<T>(string move) =>
        Bind<T>(move, m => m.Name == nameof(PowerCmd.Apply) && m.IsGenericMethod && m.GetGenericArguments()[0] == typeof(StrengthPower),
            replacement: nameof(GroupStrength));
    internal static async Task<StrengthPower?> GroupStrength(PlayerChoiceContext ctx, Creature self, decimal amount,
        Creature? source, CardModel? card, bool silent = false)
    {
        var power = await PowerCmd.Apply<StrengthPower>(ctx, self, amount, source, card, silent);
        if (Active && self.IsAlive)
            foreach (var ally in Others(self).Where(c => self.Monster is not KinPriest || c.Monster is KinFollower))
                await PowerCmd.Apply<StrengthPower>(ctx, ally, amount, source, card, silent);
        return power;
    }

    private static void Slime<T>(int count)
    {
        Status<T>(count);
        SplitPile<T>("StickyShotMove", nameof(Sticky));
    }
    private static void SplitPile<T>(string move, string wrapper) =>
        Bind<T>(move, m => m.Name == nameof(CardPileCmd.AddToCombatAndPreview), replacement: wrapper);

    private static Task OneDazed(IEnumerable<Creature> targets, PileType pile, int count, Player? source, CardPilePosition pos) =>
        Split<Dazed>(targets, pile, count, source, pos, 1);
    private static Task TwoDazed(IEnumerable<Creature> targets, PileType pile, int count, Player? source, CardPilePosition pos) =>
        Split<Dazed>(targets, pile, count, source, pos, 2);
    private static Task Infection(IEnumerable<Creature> targets, PileType pile, int count, Player? source, CardPilePosition pos) =>
        Split<MegaCrit.Sts2.Core.Models.Cards.Infection>(targets, pile, count, source, pos, 1);
    private static Task Sticky(IEnumerable<Creature> targets, PileType pile, int count, Player? source, CardPilePosition pos) =>
        Split<Slimed>(targets, pile, count + (Active ? 1 : 0), source, pos,
            targets.FirstOrDefault()?.CombatState?.Encounter is SlimesNormal ? 1 : 0);

    private static async Task Split<T>(IEnumerable<Creature> targets, PileType pile, int count, Player? source,
        CardPilePosition pos, int top) where T : CardModel
    {
        top = Active ? Math.Min(top, count) : 0;
        if (count > top) await CardPileCmd.AddToCombatAndPreview<T>(targets, pile, count - top, source, pos);
        if (top > 0) await CardPileCmd.AddToCombatAndPreview<T>(targets, PileType.Draw, top, source, CardPilePosition.Top);
    }

    private static Task<CardPileAddResult> Gaze(CardModel card, PileType pile, Player? creator, CardPilePosition pos) =>
        CardPileCmd.AddGeneratedCardToCombat(card, Active ? PileType.Draw : pile, creator, Active ? CardPilePosition.Top : pos);
    private static Task Noise(MonsterModel m) =>
        CardPileCmd.AddToCombatAndPreview<Dazed>(m.CombatState.GetOpponentsOf(m.Creature).Where(c => c.IsAlive),
            PileType.Draw, 1, null, CardPilePosition.Random);

    private static readonly Dictionary<Type, string> Doubled = [];
    private static void DoubleSingle<T>(string move, string damage)
    {
        Doubled.Add(typeof(T), "get_" + damage);
        Bind<T>(move, m => m.DeclaringType == typeof(AttackCommand) && m.Name == nameof(AttackCommand.FromMonster),
            replacement: nameof(DoubleAttack));
    }
    private static AttackCommand DoubleAttack(AttackCommand attack, MonsterModel m) =>
        (Active ? attack.WithHitCount(2) : attack).FromMonster(m);
    private static AttackIntent DoubleIntent(int damage) =>
        Active ? new MultiAttackIntent(damage, 2) : new SingleAttackIntent(damage);

    private static IEnumerable<CodeInstruction> RewriteSingle(IEnumerable<CodeInstruction> instructions, MethodBase original)
    {
        var code = instructions.ToList();
        var getter = Doubled[original.DeclaringType!];
        bool Match(IReadOnlyList<CodeInstruction> body, int i) =>
            body[i - 1].operand is MethodInfo m && m.Name == getter &&
            body[i].opcode == OpCodes.Newobj && body[i].operand is ConstructorInfo ctor &&
            ctor.DeclaringType == typeof(SingleAttackIntent);
        var baseline = PatchProcessor.GetOriginalInstructions(original);
        int expected = Enumerable.Range(1, baseline.Count - 1).Count(i => Match(baseline, i));
        var found = Enumerable.Range(1, code.Count - 1).Where(i => Match(code, i)).ToArray();
        if (expected < 1 || found.Length != expected)
        {
            bindingLost = true;
            MainFile.Logger.Warn($"Whitecar disabled: {original.DeclaringType?.Name} expected {expected} single-attack intents, found {found.Length}.");
            return code;
        }
        foreach (int i in found)
        {
            code[i].opcode = OpCodes.Call;
            code[i].operand = Method(nameof(DoubleIntent));
        }
        return code;
    }

    private const string EchoSlot = "pippi_illusion";
    [HarmonyPatch(typeof(TheObscuraNormal), nameof(TheObscuraNormal.Slots), MethodType.Getter)]
    private static class IllusionSlots
    {
        private static void Postfix(ref IReadOnlyList<string> __result)
        {
            if (Active) __result = ["illusion", EchoSlot, "obscura"];
        }
    }

    [HarmonyPatch(typeof(EncounterModel), nameof(EncounterModel.CreateScene))]
    private static class IllusionMarkers
    {
        private static void Postfix(EncounterModel __instance, Control? __result)
        {
            if (__instance is not TheObscuraNormal || !Active || __result == null || __result.HasNode(EchoSlot)) return;
            var first = __result.GetNode<Marker2D>("illusion");
            var boss = __result.GetNode<Marker2D>("obscura");
            first.Position += new Vector2(-115, 28);
            boss.Position += new Vector2(75, 0);
            __result.AddChild(new Marker2D { Name = EchoSlot, Position = first.Position.Lerp(boss.Position, .5f) + new Vector2(0, -95) });
        }
    }
    private static async Task SecondIllusion(MonsterModel m)
    {
        if (m.CombatState.Encounter is TheObscuraNormal && m.CombatState.Enemies.Any(c => c.SlotName == "illusion")
            && !m.CombatState.Enemies.Any(c => c.SlotName == EchoSlot))
            await CreatureCmd.Add<Parafright>(m.CombatState, EchoSlot);
    }

    // Repeat only the target enumeration. The second pass sees the updated piles,
    // uses the same priority/RNG, and creates an independent native Swipe for each card.
    [HarmonyPatch(typeof(ThievingHopper), "ThieveryMove")]
    private static class StealTwice
    {
        private static void Prefix(ref IReadOnlyList<Creature> targets)
        {
            if (Active) targets = targets.SelectMany(t => new[] { t, t }).ToArray();
        }
    }
}
