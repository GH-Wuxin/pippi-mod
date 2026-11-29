using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using Pippi.PippiCode.Character;

namespace Pippi.PippiCode.Powers;

public sealed class CollectionPower : InstancedPippiPower
{
    internal IReadOnlyList<CardModel> Cards { get; set; } = [];

    public override Task AfterCardChangedPiles(CardModel card, PileType oldPileType, AbstractModel? clonedBy)
    {
        if (oldPileType != PileType.Hand || card.Pile?.Type == PileType.Hand || !Cards.Contains(card))
            return Task.CompletedTask;
        Cards = Cards.Where(retained => retained != card).ToArray();
        return Cards.Count == 0 ? PowerCmd.Remove(this) : Task.CompletedTask;
    }

    public override async Task BeforeHandDraw(Player player, PlayerChoiceContext choiceContext, ICombatState combatState)
    {
        if (player != Owner.Player)
            return;
        if (Cards.FirstOrDefault(card => card.Pile?.Type == PileType.Hand) is { } retained)
        {
            int bpm = Owner.GetPowerAmount<BpmPower>();
            await PowerCmd.Apply<BpmPower>(choiceContext, Owner, Amount, Owner, retained);
            if (Owner.GetPowerAmount<BpmPower>() > bpm)
                PippiSkillDisplay.Accent(SkillStyle.Collection, SkillCue.Tempo, Owner);
        }
        await PowerCmd.Remove(this);
    }
}
