using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;
using Pippi.PippiCode.Character;

namespace Pippi.PippiCode.Powers;

public sealed class NoFailModPower : RareBuff
{
    public override PowerStackType StackType => LightMode.Current ? PowerStackType.Counter : PowerStackType.Single;
    private bool _limitedNextHit;

    public override Task AfterApplied(Creature? applier, CardModel? cardSource)
    {
        PippiSkillDisplay.SetNoFailNet(Owner, true);
        return Task.CompletedTask;
    }

    public override Task AfterRemoved(Creature oldOwner)
    {
        PippiSkillDisplay.SetNoFailNet(oldOwner, oldOwner.HasPower<NoFailModPower>());
        return Task.CompletedTask;
    }

    public override decimal ModifyHpLostAfterOstyLate(Creature target, decimal amount, ValueProp props,
        Creature? dealer, CardModel? cardSource, DamagePreviewTiming timing)
    {
        if (target != Owner || timing == DamagePreviewTiming.Poison)
            return amount;
        decimal limited = Math.Min(amount, Math.Max(0, Owner.CurrentHp - 1));
        if (timing == DamagePreviewTiming.None)
            _limitedNextHit = limited < amount;
        return limited;
    }

    public override Task AfterDamageReceived(PlayerChoiceContext context, Creature target, DamageResult result,
        ValueProp props, Creature? dealer, CardModel? cardSource)
    {
        if (target == Owner)
        {
            if (_limitedNextHit && Owner.CurrentHp == 1)
                PippiSkillDisplay.Accent(SkillStyle.NoFail, SkillCue.Rescue, Owner);
            _limitedNextHit = false;
        }
        return Task.CompletedTask;
    }

    public override bool ShouldDie(Creature creature) => creature != Owner;
    public override Task AfterPreventingDeath(Creature creature)
    {
        PippiSkillDisplay.Accent(SkillStyle.NoFail, SkillCue.Rescue, creature);
        return CreatureCmd.Heal(creature, 1);
    }

    public override Task BeforeSideTurnStart(PlayerChoiceContext choiceContext, CombatSide side,
        IReadOnlyList<Creature> participants, ICombatState combatState) =>
        side == CombatSide.Player && participants.Contains(Owner) ? (Amount > 1 && LightMode.For(Owner.Player) ? PowerCmd.Decrement(this) : PowerCmd.Remove(this)) : Task.CompletedTask;
}
