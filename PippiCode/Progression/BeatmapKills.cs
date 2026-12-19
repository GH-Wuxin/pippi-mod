using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using BaseLib.Utils;
using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.Models;
using Pippi.PippiCode.Cards;
using Pippi.PippiCode.Character;

namespace Pippi.PippiCode.Progression;

[HarmonyPatch]
internal static class BeatmapKills
{
    private static readonly SpireField<ICombatState, HashSet<Creature>> Counted = new(() => []);

    private static readonly SpireField<ICombatState, List<Player>> Pending = new(() => []);

    [HarmonyPrefix, HarmonyPatch(typeof(Hook), nameof(Hook.AfterDeath))]
    private static void OnKill(ICombatState? combatState, Creature creature, CardModel? source, bool wasRemovalPrevented)
    {
        if (source is not (DaidaiGenome or MapBounty) || combatState is null || wasRemovalPrevented ||
            !creature.IsDead || creature.Monster is null || creature.Powers.Any(power => !power.ShouldOwnerDeathTriggerFatal()) ||
            !Counted[combatState]!.Add(creature))
            return;
        var player = source.Owner;
        if (source is MapBounty)
        {
            PippiFight.For(player.Creature)?.AddCardPp(source is MapBounty { Light: true }
                ? 10 + ChartRules.For(player).Changes * 2 : source.DynamicVars["Pp"].IntValue);
            PippiAttackAccents.Show(creature, AttackAccent.BountyPaid);
            return;
        }
        if (CombatManager.Instance.IsEnding)
        {
            Pending[combatState]!.Add(player);
            return;
        }
        PippiAttackAccents.Show(creature, AttackAccent.UpgradeEmber);
        Upgrade(player);
    }

    // The native upgrade command ignores the victory hit until combat stops.
    // This hook still precedes history finalization, rewards and the victory save.
    [HarmonyPrefix, HarmonyPatch(typeof(Hook), nameof(Hook.AfterCombatEnd))]
    private static void Finish(ICombatState? combatState)
    {
        if (combatState == null) return;
        var pending = Pending[combatState]!;
        foreach (var player in pending) Upgrade(player);
        pending.Clear();
    }

    private static void Upgrade(Player player)
    {
        var candidates = player.Deck.Cards.Where(card => card.IsUpgradable).ToArray();
        if (candidates.Length > 0)
        {
            CardCmd.Upgrade(candidates[player.RunState.Rng.CombatCardGeneration.NextInt(candidates.Length)],
                CardPreviewStyle.MessyLayout);
        }
    }
}
