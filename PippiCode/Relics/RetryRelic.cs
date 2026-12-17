using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using Pippi.PippiCode.Character;
using Pippi.PippiCode.Progression.Events;

namespace Pippi.PippiCode.Relics;

public sealed class RetryRelic : PippiRelic
{
    public override RelicRarity Rarity => RelicRarity.Event;

    public override async Task AfterPlayerTurnStartLate(PlayerChoiceContext context, Player player)
    {
        if (Owner != player || IsMelted || player.PlayerCombatState?.TurnNumber != 1 ||
            CombatManager.Instance.IsOverOrEnding || player.Creature.IsDead)
            return;

        bool light = LightMode.For(player);
        int handSize = PileType.Hand.GetPile(player).Cards.Count;
        CardModel[] chosen = [];
        if (handSize > 0)
        {
            var prompt = RoomEventProgress.Text("RETRY", light ? "EXHAUST_PROMPT.LIGHT" : "EXHAUST_PROMPT.NORMAL");
            var prefs = new CardSelectorPrefs(prompt, 0, light ? Math.Min(3, handSize) : handSize)
                { RequireManualConfirmation = true };
            chosen = (await CardSelectCmd.FromHand(context, player, prefs, null, this)).ToArray();
        }
        if (CombatManager.Instance.IsOverOrEnding || player.Creature.IsDead || chosen.Length == 0)
            return;

        Flash();
        int exhausted = 0;
        foreach (var card in chosen)
        {
            if (light && card.Pile?.Type != PileType.Hand) continue;
            if ((await CardCmd.Exhaust(context, card))?.success == true) exhausted++;
        }
        int draw = light ? exhausted : chosen.Length;
        if (draw > 0 && !CombatManager.Instance.IsOverOrEnding && player.Creature.IsAlive)
            await CardPileCmd.Draw(context, draw, player);
    }
}
