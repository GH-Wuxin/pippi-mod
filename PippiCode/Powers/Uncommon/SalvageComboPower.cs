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
        await CreatureCmd.GainBlock(Owner, Math.Min(Amount, Owner.Block), ValueProp.Unpowered, null);
        if (Owner.Block > block)
            PippiSkillDisplay.Accent(SkillStyle.Salvage, SkillCue.Guard, Owner);
        await PowerCmd.Remove(this);
    }
}
