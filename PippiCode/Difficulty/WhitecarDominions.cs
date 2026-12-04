using System.Reflection;
using System.Runtime.CompilerServices;
using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Cards;
using MegaCrit.Sts2.Core.Models.Dread;
using MegaCrit.Sts2.Core.Models.Dread.Dominions;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;

namespace Pippi.PippiCode.Difficulty;

internal static partial class WhitecarRules
{
    private static void Dominions()
    {
        const string enemies = "AfterEnemiesEnteredCombat";
        const string room = nameof(DominionModel.AfterRoomEntered);
        Apply<CeremonialBeastDominion, RitualPower>(enemies, _ => 3);
        Apply<TestSubjectDominion, StrengthPower>(enemies, _ => 7);
        Apply<KaiserCrabDominion, PlatingPower>(enemies, _ => 12);
        Apply<VantomDominion, SlipperyPower>(room, n => n + 1);
        Apply<VantomDominion, SlipperyPower>(nameof(DominionModel.AfterCreatureAddedToCombat), _ =>
            RunManager.Instance.DebugOnlyGetState()?.CurrentRoom is CombatRoom { Encounter.RoomType: RoomType.Elite } ? 3 : 2);
        Bind<SoulFyshDominion>("AfterPlayersEnteredCombat", m => m.Name == nameof(CardPileCmd.AddToCombatAndPreview), "count", _ => 2);
        Apply<AeonglassDominion, AeonglassDominionPower>(room, _ => 2);
        Bind<LagavulinMatriarchDominionPower>(nameof(LagavulinMatriarchDominionPower.AfterSideTurnEnd),
            m => m.Name == nameof(PowerCmd.Remove), replacement: nameof(EndSiphon));
    }

    // Count actual end-of-turn payouts. The player turn counter may already have
    // advanced when an end hook runs, especially with extra turns and co-op.
    private static readonly ConditionalWeakTable<PowerModel, object> FirstSiphon = new();
    private static Task EndSiphon(PowerModel power) =>
        Active && FirstSiphon.TryAdd(power, new object()) ? Task.CompletedTask : PowerCmd.Remove(power);

    [HarmonyPatch(typeof(KinDominion), nameof(KinDominion.AfterRoomEntered))]
    private static class KinStart
    {
        private static bool Prefix(AbstractRoom room, ref Task __result)
        {
            if (!Active || room is not CombatRoom combat) return true;
            __result = ApplyTrio(new ThrowingPlayerChoiceContext(), combat.CombatState.Players.Select(p => p.Creature).ToArray());
            return false;
        }
    }

    private static async Task ApplyTrio(PlayerChoiceContext ctx, Creature[] targets)
    {
        await PowerCmd.Apply<WeakPower>(ctx, targets, 3, null, null);
        await PowerCmd.Apply<VulnerablePower>(ctx, targets, 3, null, null);
        await PowerCmd.Apply<FrailPower>(ctx, targets, 3, null, null);
    }

    [HarmonyPatch(typeof(WaterfallGiantDominion), "GetExplosiveAmount")]
    private static class Explosion
    {
        private static void Postfix(ref int __result) { if (Active) __result *= 2; }
    }

    [HarmonyPatch(typeof(InsatiableDominionPower), nameof(InsatiableDominionPower.DisplayAmount), MethodType.Getter)]
    private static class SandDamage
    {
        private static void Postfix(InsatiableDominionPower __instance, ref int __result)
        {
            if (Active) __result = 5 + 3 * Math.Max(0, (__instance.Owner.Player?.PlayerCombatState?.TurnNumber ?? 1) - 1);
        }
    }

    [HarmonyPatch(typeof(AeonglassDominionPower), nameof(AeonglassDominionPower.BeforeHandDraw))]
    private static class SecondWither
    {
        private static void Postfix(AeonglassDominionPower __instance, Player player, ref Task __result)
        {
            if (Active && player.Creature == __instance.Owner) __result = Add(__result, player);
        }

        private static async Task Add(Task native, Player player)
        {
            await native;
            if (player.Creature.CombatState is { } combat)
                await CardPileCmd.AddGeneratedCardToCombat(combat.CreateCard<Wither>(player), PileType.Draw, null, CardPilePosition.Top);
        }
    }

    [HarmonyPatch(typeof(YouAreMinePower), nameof(YouAreMinePower.AfterPlayerTurnStart))]
    private static class QueenStart
    {
        private static bool Prefix(YouAreMinePower __instance, PlayerChoiceContext choiceContext, Player player, ref Task __result)
        {
            if (!Active || player.Creature != __instance.Owner || player.PlayerCombatState?.TurnNumber is not >= 2) return true;
            __result = BindCards(choiceContext, __instance);
            return false;
        }

        private static async Task BindCards(PlayerChoiceContext ctx, PowerModel power)
        {
            await PowerCmd.Apply<ChainsOfBindingPower>(ctx, power.Owner, 2, null, null);
            await ApplyTrio(ctx, [power.Owner]);
            await PowerCmd.Remove(power);
        }
    }

    // The actual Knowledge Demon also offers these cards. Change them only while
    // its Dominion is present, which the native run removes before the boss.
    private static bool Knowledge => Active && RunManager.Instance.DebugOnlyGetState()?.Dominion is KnowledgeDemonDominion;

    [HarmonyPatch]
    private static class DisableOldCurseActions
    {
        private static IEnumerable<MethodBase> TargetMethods()
        {
            yield return AccessTools.DeclaredMethod(typeof(SlothPower), nameof(SlothPower.BeforeCardPlayed));
            yield return AccessTools.DeclaredMethod(typeof(AmnesiaPower), nameof(AmnesiaPower.AfterPlayerTurnStart));
            yield return AccessTools.DeclaredMethod(typeof(AmnesiaPower), nameof(AmnesiaPower.AfterSideTurnEnd));
        }
        private static bool Prefix(ref Task __result)
        {
            if (!Knowledge) return true;
            __result = Task.CompletedTask;
            return false;
        }
    }

    [HarmonyPatch(typeof(SlothPower), nameof(SlothPower.DisplayAmount), MethodType.Getter)]
    private static class SlothSurcharge
    {
        private static void Postfix(ref int __result) { if (Knowledge) __result = 1; }
    }

    [HarmonyPatch(typeof(SlothPower), nameof(SlothPower.ShouldPlay))]
    private static class RemovePlayCap
    {
        private static void Postfix(ref bool __result) { if (Knowledge) __result = true; }
    }

    [HarmonyPatch(typeof(Hook), nameof(Hook.ModifyEnergyCostInCombat))]
    private static class SlothCost
    {
        private static void Postfix(CardModel card, ref decimal __result)
        {
            if (__result >= 0 && Knowledge && card.Pile?.Type == PileType.Hand && !card.EnergyCost.CostsX &&
                card.Owner.Creature.HasPower<SlothPower>()) __result++;
        }
    }

    [HarmonyPatch(typeof(AmnesiaPower), nameof(AmnesiaPower.ModifyHandDraw))]
    private static class RemoveOpeningPenalty
    {
        private static void Postfix(decimal count, ref decimal __result) { if (Knowledge) __result = count; }
    }

    // Every draw (including the single-card overload and opening hand) converges here.
    [HarmonyPatch(typeof(CardPileCmd), nameof(CardPileCmd.Draw), typeof(PlayerChoiceContext), typeof(decimal), typeof(Player), typeof(bool))]
    private static class DrawOneLess
    {
        [HarmonyPriority(Priority.Last)]
        private static void Prefix(Player player, ref decimal count)
        {
            if (Knowledge && player.Creature.HasPower<AmnesiaPower>()) count = Math.Max(0, count - 1);
        }
    }

    private static LocString WhiteText(string key) => new("powers", "PIPPI-WHITECAR." + key);

    [HarmonyPatch(typeof(DominionModel), nameof(DominionModel.Description), MethodType.Getter)]
    private static class DominionText
    {
        private static void Postfix(DominionModel __instance, ref LocString __result)
        {
            if (!Active) return;
            string? key = __instance switch
            {
                CeremonialBeastDominion => "ritual",
                KinDominion => "kin",
                LagavulinMatriarchDominion => "siphon",
                SoulFyshDominion => "beckon",
                InsatiableDominion => "sand",
                AeonglassDominion => "wither",
                QueenDominion => "queen",
                TestSubjectDominion => "strength",
                _ => null
            };
            if (key != null) __result = WhiteText(key);
        }
    }

    private static int PartySize(DominionModel d) =>
        (!d.IsCanonical ? d.RunState : RunManager.Instance.DebugOnlyGetState())?.Players.Count ?? 1;

    [HarmonyPatch]
    private static class ScaledText
    {
        private static IEnumerable<MethodBase> TargetMethods()
        {
            yield return AccessTools.PropertyGetter(typeof(KaiserCrabDominion), nameof(DominionModel.Description));
            yield return AccessTools.PropertyGetter(typeof(VantomDominion), nameof(DominionModel.Description));
        }

        private static bool Prefix(DominionModel __instance, ref LocString __result)
        {
            if (!Active) return true;
            int players = PartySize(__instance);
            if (__instance is KaiserCrabDominion)
            {
                __result = new("ascension", "DREAD.KAISER_CRAB.description");
                __result.Add("Plating", PlatingPower.GetScaledAmountForMultiplayer(players, 12m));
            }
            else
            {
                __result = new("ascension", "DREAD.VANTOM.description");
                __result.Add("NormalSlippery", SlipperyPower.GetScaledAmountForMultiplayer(players, 2m));
                __result.Add("EliteSlippery", SlipperyPower.GetScaledAmountForMultiplayer(players, 3m));
            }
            return false;
        }
    }

    [HarmonyPatch]
    private static class DominionTips
    {
        private static IEnumerable<MethodBase> TargetMethods() =>
            new[] { typeof(KinDominion), typeof(QueenDominion), typeof(CeremonialBeastDominion), typeof(KaiserCrabDominion), typeof(TestSubjectDominion) }
                .Select(t => AccessTools.PropertyGetter(t, nameof(DominionModel.ExtraHoverTips)));

        private static bool Prefix(DominionModel __instance, ref IEnumerable<IHoverTip> __result)
        {
            if (!Active) return true;
            __result = __instance switch
            {
                CeremonialBeastDominion => HoverTipFactory.FromPowerWithPowerHoverTips<RitualPower>(3),
                TestSubjectDominion => HoverTipFactory.FromPowerWithPowerHoverTips<StrengthPower>(7),
                KaiserCrabDominion => HoverTipFactory.FromPowerWithPowerHoverTips<PlatingPower>(
                    (int)PlatingPower.GetScaledAmountForMultiplayer(PartySize(__instance), 12m)),
                _ => (__instance is QueenDominion ? HoverTipFactory.FromPowerWithPowerHoverTips<ChainsOfBindingPower>(2) : [])
                    .Concat(HoverTipFactory.FromPowerWithPowerHoverTips<WeakPower>(3))
                    .Concat(HoverTipFactory.FromPowerWithPowerHoverTips<VulnerablePower>(3))
                    .Concat(HoverTipFactory.FromPowerWithPowerHoverTips<FrailPower>(3))
            };
            return false;
        }
    }

    [HarmonyPatch(typeof(CardModel), nameof(CardModel.Description), MethodType.Getter)]
    private static class CurseChoices
    {
        private static void Postfix(CardModel __instance, ref LocString __result)
        {
            if (__instance is Sloth or Amnesia && Knowledge) __result = WhiteText(__instance is Sloth ? "sloth" : "amnesia");
        }
    }

    [HarmonyPatch]
    private static class PowerText
    {
        private static IEnumerable<MethodBase> TargetMethods()
        {
            yield return AccessTools.PropertyGetter(typeof(PowerModel), nameof(PowerModel.Description));
            yield return AccessTools.PropertyGetter(typeof(PowerModel), nameof(PowerModel.SmartDescription));
        }
        private static void Postfix(PowerModel __instance, ref LocString __result)
        {
            if (!Active) return;
            string? key = __instance switch
            {
                SlothPower when Knowledge => "sloth",
                AmnesiaPower when Knowledge => "amnesia",
                YouAreMinePower => "queenPending",
                LagavulinMatriarchDominionPower => "siphon",
                InsatiableDominionPower => __result.LocEntryKey.EndsWith(".smartDescription", StringComparison.Ordinal) ? "sandNow" : "sand",
                AeonglassDominionPower => "wither",
                WitheringPresencePower => "presence",
                TenderPower => "tender",
                ReattachPower => "reattach",
                _ => null
            };
            if (key != null) __result = WhiteText(key);
        }
    }
}
