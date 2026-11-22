using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;

namespace Pippi.PippiCode.Powers;

public sealed class CollectionPower : InstancedPippiPower
{
    internal CardModel? Card { get; set; }

    public override Task AfterCardChangedPiles(CardModel card, PileType oldPileType, AbstractModel? clonedBy) =>
        card == Card && oldPileType == PileType.Hand && card.Pile?.Type != PileType.Hand
            ? PowerCmd.Remove(this) : Task.CompletedTask;

    public override async Task BeforeHandDraw(Player player, PlayerChoiceContext choiceContext, ICombatState combatState)
    {
        if (player != Owner.Player)
            return;
        if (Card?.Pile?.Type == PileType.Hand)
            await PowerCmd.Apply<BpmPower>(choiceContext, Owner, Amount, Owner, Card);
        await PowerCmd.Remove(this);
    }
}
