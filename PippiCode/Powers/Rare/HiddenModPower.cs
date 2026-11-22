using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;

namespace Pippi.PippiCode.Powers;

public sealed class HiddenModPower : InstancedPippiPower
{
    private int _ownerTurns;
    private bool _blocksAttacks;

    public override Task BeforeSideTurnStart(PlayerChoiceContext choiceContext, CombatSide side,
        IReadOnlyList<Creature> participants, ICombatState combatState)
    {
        if (!participants.Contains(Owner))
            return Task.CompletedTask;
        _ownerTurns++;
        _blocksAttacks = _ownerTurns == 1;
        return _ownerTurns % 2 == 0
            ? PowerCmd.Apply<IntangiblePower>(choiceContext, Owner, 1, Owner, null)
            : Task.CompletedTask;
    }

    public override bool ShouldPlay(CardModel card, AutoPlayType autoPlayType) =>
        !_blocksAttacks || card.Owner != Owner.Player || card.Type != CardType.Attack;

    public override Task AfterSideTurnEnd(PlayerChoiceContext choiceContext, CombatSide side, IEnumerable<Creature> participants)
    {
        if (participants.Contains(Owner))
            _blocksAttacks = false;
        return Task.CompletedTask;
    }
}
