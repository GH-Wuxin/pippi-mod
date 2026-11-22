using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Factories;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using Pippi.PippiCode.Cards;
using Pippi.PippiCode.Character;

namespace Pippi.PippiCode.Powers;

public sealed class ModFormPower : InstancedPippiPower
{
    public override async Task BeforeHandDraw(Player player, PlayerChoiceContext choiceContext, ICombatState combatState)
    {
        if (player != Owner.Player)
            return;
        var mods = ModelDb.CardPool<PippiCardPool>().AllCards.OfType<PippiModCard>();
        if (CardFactory.GetDistinctForCombat(player, mods, 1, player.RunState.Rng.CombatCardGeneration)
            .FirstOrDefault() is not PippiModCard card)
            return;
        if (Amount >= 2)
            CardCmd.Upgrade(card);
        card.ApplyModFormKeywords();
        await CardPileCmd.AddGeneratedCardToCombat(card, PileType.Hand, player);
    }
}
