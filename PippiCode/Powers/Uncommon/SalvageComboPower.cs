using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.ValueProps;
using Pippi.PippiCode.Character;

namespace Pippi.PippiCode.Powers;

public sealed class SalvageComboPower : InstancedPippiPower
{
    public override async Task BeforeSideTurnEnd(PlayerChoiceContext choiceContext, CombatSide side, IEnumerable<Creature> participants)
    {
        if (!participants.Contains(Owner))
            return;
        int block = Owner.Block;
        await PippiCombatAnimations.GainBlockWithCustomVisual(Owner, Math.Min(Amount, Owner.Block));
        if (Owner.Block > block)
            PippiSkillDisplay.SetWear(Owner, SkillStyle.Salvage, Amount, reacted: true);
        await PowerCmd.Remove(this);
    }
}
