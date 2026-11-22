using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;

namespace Pippi.PippiCode.Powers;

public sealed class BookmarkPower : InstancedPippiPower
{
    public override async Task BeforeHandDraw(Player player, PlayerChoiceContext choiceContext, ICombatState combatState)
    {
        if (player != Owner.Player)
            return;
        int missing = Amount - Owner.GetPowerAmount<BpmPower>();
        if (missing > 0)
            await PowerCmd.Apply<BpmPower>(choiceContext, Owner, missing, Owner, null);
        await PowerCmd.Remove(this);
    }
}
