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

[HarmonyPatch(typeof(Hook), nameof(Hook.AfterDeath))]
internal static class BeatmapKills
{
    private static readonly SpireField<ICombatState, HashSet<Creature>> Counted = new(() => []);

    private static void Prefix(ICombatState? combatState, Creature creature, CardModel? source, bool wasRemovalPrevented)
    {
        if (source is not DaidaiGenome || combatState is null || wasRemovalPrevented ||
            !creature.IsDead || creature.Monster is null || creature.Powers.Any(power => !power.ShouldOwnerDeathTriggerFatal()) ||
            !Counted[combatState]!.Add(creature))
            return;
        var player = source.Owner;
        var candidates = player.Deck.Cards.Where(card => card.IsUpgradable).ToArray();
        if (candidates.Length > 0)
        {
            PippiAttackAccents.Show(creature, AttackAccent.UpgradeEmber);
            CardCmd.Upgrade(candidates[player.RunState.Rng.CombatCardGeneration.NextInt(candidates.Length)],
                CardPreviewStyle.MessyLayout);
        }
    }
}
