using BaseLib.Utils;
using HarmonyLib;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using MegaCrit.Sts2.Core.Rooms;
using Pippi.PippiCode.Cards;

namespace Pippi.PippiCode.Progression;

internal static class BeatmapKills
{
    private sealed class Kills
    {
        internal readonly HashSet<Creature> Counted = [];
        internal readonly Dictionary<Player, int> Upgrades = [];
        internal readonly Dictionary<Player, int> Pp = [];
    }

    private static readonly SpireField<ICombatState, Kills> ByCombat = new(() => new());

    [HarmonyPatch(typeof(Hook), nameof(Hook.AfterDeath))]
    private static class Record
    {
        private static void Prefix(ICombatState? combatState, Creature creature, CardModel? source, bool wasRemovalPrevented)
        {
            if (wasRemovalPrevented || !creature.IsDead || creature.Monster is null || combatState is null)
                return;
            var kills = ByCombat[combatState]!;
            if (!kills.Counted.Add(creature))
                return;
            if (source is DaidaiGenome && creature.Powers.All(p => p.ShouldOwnerDeathTriggerFatal()))
                kills.Upgrades[source.Owner] = kills.Upgrades.GetValueOrDefault(source.Owner) + 1;

            if (!creature.IsPrimaryEnemy || combatState.RunState.CurrentRoom is not CombatRoom { RoomType: RoomType.Elite or RoomType.Boss } room)
                return;
            foreach (var player in combatState.Players)
            {
                var payout = PpWallet.ZenithPayout(player);
                int reward = room.RoomType == RoomType.Boss ? payout.Boss : payout.Elite;
                if (reward > 0)
                    kills.Pp[player] = kills.Pp.GetValueOrDefault(player) + reward;
            }
        }
    }

    internal static int TakePp(ICombatState combat, Player player) =>
        ByCombat[combat]!.Pp.Remove(player, out int earned) ? earned : 0;

    [HarmonyPatch(typeof(Hook), nameof(Hook.AfterCombatVictory))]
    private static class Victory
    {
        private static void Postfix(ICombatState combatState, CombatRoom room, ref Task __result) =>
            __result = Settle(__result, combatState, room);

        private static async Task Settle(Task previous, ICombatState combat, CombatRoom room)
        {
            await previous;
            var kills = ByCombat[combat]!;
            foreach (var player in combat.Players)
            {
                // Pippi's regular reward already includes these points. Other characters can acquire the card too.
                int pp = TakePp(combat, player);
                if (pp > 0)
                    room.AddExtraReward(player, new PpCombatReward(player, new PpResult("Blue Zenith", pp)));
                if (!kills.Upgrades.Remove(player, out int count))
                    continue;
                for (int i = 0; i < count && player.Deck.Cards.Any(c => c.IsUpgradable); i++)
                {
                    var prefs = new CardSelectorPrefs(CardSelectorPrefs.UpgradeSelectionPrompt, 1);
                    var choice = (await CardSelectCmd.FromDeckForUpgrade(player, prefs)).FirstOrDefault();
                    if (choice is null)
                        break;
                    CardCmd.Upgrade(choice, CardPreviewStyle.MessyLayout);
                }
            }
        }
    }
}
