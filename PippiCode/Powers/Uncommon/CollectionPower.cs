using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using Pippi.PippiCode.Character;

namespace Pippi.PippiCode.Powers;

public sealed class CollectionPower : InstancedPippiPower
{
    private IReadOnlyList<CardModel> _cards = [];
    internal IReadOnlyList<CardModel> Cards
    {
        get => _cards;
        set
        {
            _cards = value;
            PippiSkillDisplay.UpdateCollectionFolder(Owner);
        }
    }

    public override Task AfterRemoved(Creature oldOwner)
    {
        PippiSkillDisplay.UpdateCollectionFolder(oldOwner);
        return Task.CompletedTask;
    }

    public override Task AfterCardChangedPiles(CardModel card, PileType oldPileType, AbstractModel? clonedBy)
    {
        if (oldPileType != PileType.Hand || card.Pile?.Type == PileType.Hand || !Cards.Contains(card))
            return Task.CompletedTask;
        Cards = Cards.Where(retained => retained != card).ToArray();
        return Cards.Count == 0 ? PowerCmd.Remove(this) : Task.CompletedTask;
    }

    public override Task AfterFlush(PlayerChoiceContext context, Player player,
        IReadOnlyCollection<CardModel> flushedCards, IReadOnlyCollection<CardModel> retainedCards)
    {
        if (player == Owner.Player) Cards = Cards.Where(retainedCards.Contains).ToArray();
        return Task.CompletedTask;
    }

    public override async Task BeforeHandDraw(Player player, PlayerChoiceContext choiceContext, ICombatState combatState)
    {
        if (player != Owner.Player)
            return;
        foreach (var card in Cards.Where(c => c.Pile?.Type == PileType.Hand && !c.EnergyCost.CostsX))
            card.EnergyCost.AddThisTurn(-1);
        if (Cards.Count > 0) PippiSkillDisplay.Accent(SkillStyle.Collection, SkillCue.Tempo, Owner);
        await PowerCmd.Remove(this);
    }
}
