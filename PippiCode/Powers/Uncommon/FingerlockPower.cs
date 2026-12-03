using Godot;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using Pippi.PippiCode.Character;

namespace Pippi.PippiCode.Powers;

public sealed class FingerlockPower : InstancedPippiPower
{
    public override PowerType Type => PowerType.Debuff;
    private bool _targetTurnStarted;
    private int _strengthLost;
    private Node2D? _binding;

    public override async Task AfterApplied(Creature? applier, CardModel? cardSource)
    {
        int before = Owner.GetPowerAmount<StrengthPower>();
        await PowerCmd.Apply<StrengthPower>(new ThrowingPlayerChoiceContext(), Owner, -Amount, applier, cardSource);
        _strengthLost = Math.Max(0, before - Owner.GetPowerAmount<StrengthPower>());
        if (_strengthLost > 0)
        {
            _binding = PippiTargetMark.Attach(Owner, TargetMark.Fingerlock, _strengthLost);
            PippiAttackAccents.Show(Owner, AttackAccent.FingerBind);
        }
    }

    public override Task BeforeSideTurnStart(PlayerChoiceContext choiceContext, CombatSide side,
        IReadOnlyList<Creature> participants, ICombatState combatState)
    {
        if (participants.Contains(Owner))
            _targetTurnStarted = true;
        return Task.CompletedTask;
    }

    public override Task AfterSideTurnEnd(PlayerChoiceContext choiceContext, CombatSide side, IEnumerable<Creature> participants) =>
        _targetTurnStarted && participants.Contains(Owner) ? PowerCmd.Remove(this) : Task.CompletedTask;

    public override Task AfterRemoved(Creature oldOwner)
    {
        PippiTargetMark.Release(_binding);
        _binding = null;
        int restore = _strengthLost;
        _strengthLost = 0;
        return restore > 0 && oldOwner.IsAlive
            ? PowerCmd.Apply<StrengthPower>(new ThrowingPlayerChoiceContext(), oldOwner, restore, oldOwner, null)
            : Task.CompletedTask;
    }
}
