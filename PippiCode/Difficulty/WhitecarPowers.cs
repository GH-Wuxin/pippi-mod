using System.Runtime.CompilerServices;
using HarmonyLib;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Cards;
using MegaCrit.Sts2.Core.Models.Monsters;
using MegaCrit.Sts2.Core.Models.Powers;
using Pippi.PippiCode.Powers;

namespace Pippi.PippiCode.Difficulty;

internal static partial class WhitecarRules
{
    private static void MonsterPowers(Harmony harmony)
    {
        foreach (var type in Doubled.Keys)
        {
            var transpiler = Own(nameof(RewriteSingle));
            transpiler.priority = Priority.Last;
            harmony.Patch(AccessTools.DeclaredMethod(type, Moves), transpiler: transpiler);
        }
        foreach (string move in new[] { nameof(TenderPower.AfterCardPlayed), nameof(TenderPower.AfterSideTurnEnd) })
        {
            Bind<TenderPower>(move, m => m.Name == nameof(PowerCmd.Apply) && m.IsGenericMethod &&
                m.GetGenericArguments()[0] == typeof(StrengthPower), replacement: nameof(TenderStrength));
            Bind<TenderPower>(move, m => m.Name == nameof(PowerCmd.Apply) && m.IsGenericMethod &&
                m.GetGenericArguments()[0] == typeof(DexterityPower), replacement: nameof(TenderDexterity));
        }
        Bind<WitheringPresencePower>(nameof(WitheringPresencePower.AfterCardPlayed),
            m => m.Name == "set_BaseValue", "#0", n => n == 6 ? 4 : n, count: 2);
    }

    [HarmonyPatch(typeof(Hook), nameof(Hook.ModifyPowerAmountReceived))]
    private static class Gunner
    {
        private static void Postfix(PowerModel canonicalPower, Creature target, ref decimal __result)
        {
            if (canonicalPower is StrengthPower && __result > 0 && target.Monster is TurretOperator && Active) __result++;
        }
    }

    [HarmonyPatch(typeof(PowerModel), nameof(PowerModel.ApplyInternal))]
    private static class OpeningPowers
    {
        private static void Prefix(PowerModel __instance, Creature owner, ref decimal amount)
        {
            if (amount == 0 || !Active) return;
            switch (__instance)
            {
                case SlothPower when Knowledge:
                    amount = 1;
                    break;
                case ReattachPower when owner.Monster is DecimillipedeSegment:
                    // At this point the segment has its final HP and native multiplayer scaling has run.
                    amount = Math.Ceiling(owner.MaxHp * .8m);
                    break;
                case ShrinkPower when __instance.Applier?.Monster is ShrinkerBeetle:
                    __instance.DynamicVars["DamageDecrease"].BaseValue = 45;
                    break;
                case FlutterPower when owner.Monster is ThievingHopper:
                    __instance.DynamicVars["DamageDecrease"].BaseValue = 75;
                    break;
                case CrabRagePower:
                    __instance.DynamicVars.Strength.BaseValue = 12;
                    break;
                case WitheringPresencePower when owner.Monster is Aeonglass:
                    __instance.DynamicVars["CardsLeft"].BaseValue = 4;
                    break;
            }
        }
    }

    [HarmonyPatch(typeof(FlutterPower), nameof(FlutterPower.ModifyDamageMultiplicative))]
    private static class Flight
    {
        private static void Postfix(FlutterPower __instance, ref decimal __result)
        {
            // Vanilla uses the displayed reduction itself as the multiplier (both are 50% there).
            if (__result != 1 && __instance.Owner.Monster is ThievingHopper && Active) __result = .25m;
        }
    }

    [HarmonyPatch(typeof(TheForgotten), "DreadDamage", MethodType.Getter)]
    private static class EffectiveDexterity
    {
        private static void Postfix(TheForgotten __instance, ref int __result) =>
            __result -= __instance.Creature.GetPowerAmount<OopartPower>();
    }

    [HarmonyPatch(typeof(Aeonglass), nameof(Aeonglass.MatchWitherToUpgradeCount))]
    private static class StrongerWither
    {
        private static readonly ConditionalWeakTable<Wither, object> Adjusted = new();
        private static void Postfix(Wither wither)
        {
            if (Active && Adjusted.TryAdd(wither, new object())) wither.DynamicVars.Damage.BaseValue += 2;
        }
    }

    // Record only the losses that actually landed. Artifact can block either stat independently.
    private sealed class Debt { internal int Strength, Dexterity; }
    private static readonly ConditionalWeakTable<TenderPower, Debt> Debts = new();
    private static Task<StrengthPower?> TenderStrength(PlayerChoiceContext ctx, Creature target, decimal amount,
        Creature? applier, CardModel? card, bool silent) => Tender<StrengthPower>(ctx, target, amount, applier, card, silent);
    private static Task<DexterityPower?> TenderDexterity(PlayerChoiceContext ctx, Creature target, decimal amount,
        Creature? applier, CardModel? card, bool silent) => Tender<DexterityPower>(ctx, target, amount, applier, card, silent);

    private static async Task<T?> Tender<T>(PlayerChoiceContext ctx, Creature target, decimal amount,
        Creature? applier, CardModel? card, bool silent) where T : PowerModel
    {
        if (!Active || target.GetPower<TenderPower>() is not { } tender)
            return await PowerCmd.Apply<T>(ctx, target, amount, applier, card, silent);
        var debt = Debts.GetOrCreateValue(tender);
        bool strength = typeof(T) == typeof(StrengthPower);
        int owed = strength ? debt.Strength : debt.Dexterity;
        int before = target.GetPowerAmount<T>();
        var power = await PowerCmd.Apply<T>(ctx, target, amount < 0 ? -2 : owed, applier, card, silent);
        owed = amount < 0 ? owed + Math.Max(0, before - target.GetPowerAmount<T>()) : 0;
        if (strength) debt.Strength = owed;
        else debt.Dexterity = owed;
        return power;
    }
}
