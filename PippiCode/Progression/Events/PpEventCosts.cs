using System.Collections.Concurrent;
using System.Runtime.CompilerServices;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Gold;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Events;
using MegaCrit.Sts2.Core.Models.Relics;
using MegaCrit.Sts2.Core.ValueProps;

namespace Pippi.PippiCode.Progression;

[Flags]
internal enum PpWaiver { None = 0, Damage = 1, MaxHp = 2, Curse = 4, Gold = 8, Potion = 16, Relic = 32 }

[HarmonyPatch]
internal static class PpEventCosts
{
    internal sealed record Payment(EventModel Room, PpWaiver Waiver, LocString? Result);
    internal static readonly AsyncLocal<Payment?> Current = new();
    private static bool Covers(Player? player, PpWaiver cost) =>
        Current.Value is { } p && p.Room.Owner == player && (p.Waiver & cost) != 0;

    // Redirect only cost sites in these event handlers. Combat, relic hooks and nested rewards
    // still run their own damage, purchases and curses even while the event action is awaiting UI.
    private static readonly (Type Type, string Name)[] Sites = [
        (typeof(BrainLeech),"Rip"), (typeof(CrystalSphere),"PaymentPlan"),
        (typeof(DollRoom),"TakeSomeTime"), (typeof(DollRoom),"Examine"),
        (typeof(RanwidTheElder),"GiveGold"), (typeof(RelicTrader),"Trade"),
        (typeof(SlipperyBridge),"HoldOn"), (typeof(StoneOfAllTime),"Lift"),
        (typeof(TheLegendsWereTrue),"SlowlyFindAnExit"), (typeof(ThisOrThat),"Plain"), (typeof(ThisOrThat),"Ornate"),
        (typeof(SunkenStatue),"DiveIntoWater"), (typeof(DenseVegetation),"TrudgeOn"),
        (typeof(JungleMazeAdventure),"DontNeedHelp"), (typeof(TabletOfTruth),"LoseMaxHpAndUpgrade"),
        (typeof(UnrestSite),"Rest"), (typeof(UnrestSite),"Kill"), (typeof(AbyssalBaths),"OnImmerse"),
        (typeof(DrowningBeacon),"ClimbOption"), (typeof(EndlessConveyor),"GrabSomethingOffTheBelt"),
        (typeof(PunchOff),"Nab"), (typeof(SunkenTreasury),"SecondChest"), (typeof(TrashHeap),"DiveIn"),
        (typeof(WaterfallOfObviousSecrets),"BeatUp"), (typeof(WaterfallOfObviousSecrets),"Negotiate"),
        (typeof(ColossalFlower),"DealReachDeeperDamage"), (typeof(MegaCrit.Sts2.Core.Models.Events.LostWisp),"Claim"),
        (typeof(ZenWeaver),"BreathingTechniques"), (typeof(FragrantMushroom),"AfterObtained"),
        (typeof(Reflections),"Shatter"), (typeof(ShrineOfTheWarlord),"TakeWings"), (typeof(ThermaeNonupeipe),"DrinkWaters")
    ];

    private static readonly ConcurrentDictionary<MethodBase, (Type Type, string Name)> SiteBodies = new();
    private static readonly ConcurrentDictionary<(Type Type, string Name), bool> Bound = new();

    internal static bool CanWaive(EventModel room, PpWaiver waiver)
    {
        if (waiver == PpWaiver.None) return true;
        // Hungry for Mushrooms delegates its damage to the selected relic.
        Type type = room is HungryForMushrooms ? typeof(FragrantMushroom) : room.GetType();
        var owned = Sites.Where(site => site.Type == type).ToArray();
        return owned.Length > 0 && owned.All(site => Bound.TryGetValue(site, out bool ready) && ready);
    }

    private static IEnumerable<MethodBase> TargetMethods()
    {
        foreach (var site in Sites)
        {
            var method = AccessTools.DeclaredMethod(site.Type, site.Name);
            if (method?.GetCustomAttribute<AsyncStateMachineAttribute>() != null &&
                AccessTools.AsyncMoveNext(method) is { } body)
            {
                SiteBodies[body] = site;
                yield return body;
            }
            else
                MainFile.Logger.Warn($"PP events: {site.Type.Name}.{site.Name} was not found; native costs remain unchanged.");
        }
    }

    private static string? Wrapper(MethodInfo method) => method.DeclaringType switch
    {
        var t when t == typeof(CreatureCmd) && method.Name == nameof(CreatureCmd.Damage) => nameof(Damage),
        var t when t == typeof(CreatureCmd) && method.Name == nameof(CreatureCmd.LoseMaxHp) => nameof(LoseMaxHp),
        var t when t == typeof(CardPileCmd) && method.Name == nameof(CardPileCmd.AddCurseToDeck) => nameof(AddCurse),
        var t when t == typeof(CardPileCmd) && method.Name == nameof(CardPileCmd.AddCursesToDeck) => nameof(AddCurses),
        var t when t == typeof(PlayerCmd) && method.Name == nameof(PlayerCmd.LoseGold) => nameof(LoseGold),
        var t when t == typeof(PlayerCmd) && method.Name == nameof(PlayerCmd.GainGold) => nameof(GainGold),
        var t when t == typeof(PotionCmd) && method.Name == nameof(PotionCmd.Discard) => nameof(Discard),
        var t when t == typeof(RelicCmd) && method.Name == nameof(RelicCmd.Remove) => nameof(Remove),
        _ => null
    };

    private static MethodInfo? CostCall(CodeInstruction instruction) =>
        instruction.opcode == OpCodes.Call && instruction.operand is MethodInfo method && Wrapper(method) != null
            ? method : null;

    [HarmonyPriority(Priority.Last)]
    private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions,
        MethodBase __originalMethod)
    {
        var code = instructions.ToList();
        var site = SiteBodies[__originalMethod];
        Bound[site] = false;
        try
        {
            var expected = PatchProcessor.GetOriginalInstructions(__originalMethod)
                .Select(CostCall).OfType<MethodInfo>().GroupBy(m => m).ToDictionary(group => group.Key, group => group.Count());
            var calls = code.Select(op => (Op: op, Native: CostCall(op))).Where(x => x.Native != null).ToArray();
            var found = calls.GroupBy(x => x.Native!).ToDictionary(group => group.Key, group => group.Count());
            if (expected.Count == 0 || expected.Count != found.Count ||
                expected.Any(pair => !found.TryGetValue(pair.Key, out int count) || count != pair.Value))
            {
                MainFile.Logger.Warn($"PP events: {site.Type.Name}.{site.Name} cost calls changed; waiver disabled.");
                return code;
            }

            var rewrites = calls.Select(x => (x.Op, Native: x.Native!, Replacement:
                AccessTools.Method(typeof(PpEventCosts), Wrapper(x.Native!)!,
                    x.Native!.GetParameters().Select(p => p.ParameterType).ToArray(),
                    x.Native.IsGenericMethod ? x.Native.GetGenericArguments() : null))).ToArray();
            if (rewrites.Any(x => x.Replacement?.ReturnType != x.Native.ReturnType))
            {
                MainFile.Logger.Warn($"PP events: {site.Type.Name}.{site.Name} has no matching cost wrapper; waiver disabled.");
                return code;
            }
            foreach (var (op, _, replacement) in rewrites)
                op.operand = replacement;
            Bound[site] = true;
            return code;
        }
        catch (Exception error)
        {
            MainFile.Logger.Warn($"PP events: could not validate {site.Type.Name}.{site.Name}; waiver disabled: {error}");
            return code;
        }
    }

    [HarmonyPatch(typeof(TabletOfTruth), "LoseMaxHpAndUpgrade")]
    private static class ProtectTablet
    {
        private static void Prefix(TabletOfTruth __instance, ref decimal hp)
        {
            if (Covers(__instance.Owner, PpWaiver.MaxHp)) hp = 0;
        }
    }

    private static Task<IEnumerable<DamageResult>> Damage(PlayerChoiceContext ctx, Creature target, DamageVar amount,
        Creature? dealer, CardModel? source, CardPlay? play) => Covers(target.Player, PpWaiver.Damage)
        ? Task.FromResult(Enumerable.Empty<DamageResult>()) : CreatureCmd.Damage(ctx, target, amount, dealer, source, play);
    private static Task<IEnumerable<DamageResult>> Damage(PlayerChoiceContext ctx, Creature target, decimal amount,
        ValueProp props, Creature? dealer, CardModel? source, CardPlay? play) => Covers(target.Player, PpWaiver.Damage)
        ? Task.FromResult(Enumerable.Empty<DamageResult>()) : CreatureCmd.Damage(ctx, target, amount, props, dealer, source, play);
    private static Task<IEnumerable<DamageResult>> Damage(PlayerChoiceContext ctx, Creature target, decimal amount,
        ValueProp props, CardModel? source, CardPlay? play) => Covers(target.Player, PpWaiver.Damage)
        ? Task.FromResult(Enumerable.Empty<DamageResult>()) : CreatureCmd.Damage(ctx, target, amount, props, source, play);
    private static Task LoseMaxHp(PlayerChoiceContext ctx, Creature creature, decimal amount, CardModel? source) =>
        Covers(creature.Player, PpWaiver.MaxHp) ? Task.CompletedTask : CreatureCmd.LoseMaxHp(ctx, creature, amount, source);
    private static Task<CardModel?> AddCurse<T>(Player player) where T : CardModel =>
        Covers(player, PpWaiver.Curse) ? Task.FromResult<CardModel?>(null) : CardPileCmd.AddCurseToDeck<T>(player);
    private static Task<IEnumerable<CardPileAddResult>> AddCurses(IEnumerable<CardModel> curses, Player player) =>
        Covers(player, PpWaiver.Curse) ? Task.FromResult(Enumerable.Empty<CardPileAddResult>()) : CardPileCmd.AddCursesToDeck(curses, player);
    private static Task LoseGold(decimal amount, Player player, GoldLossType reason) =>
        Covers(player, PpWaiver.Gold) ? Task.CompletedTask : PlayerCmd.LoseGold(amount, player, reason);
    private static Task GainGold(decimal amount, Player player, bool wasStolenBack)
    {
        // Only these two paid offers quote a fixed payout; vanilla choices use their seed's roll.
        if (Current.Value is { } payment && payment.Room.Owner == player)
            amount = payment.Room switch { JungleMazeAdventure => 150, SunkenTreasury => 333, _ => amount };
        return PlayerCmd.GainGold(amount, player, wasStolenBack);
    }
    private static Task Discard(PotionModel potion) => Covers(potion.Owner, PpWaiver.Potion) ? Task.CompletedTask : PotionCmd.Discard(potion);
    private static Task Remove(RelicModel relic) => Covers(relic.Owner, PpWaiver.Relic) ? Task.CompletedTask : RelicCmd.Remove(relic);
}
