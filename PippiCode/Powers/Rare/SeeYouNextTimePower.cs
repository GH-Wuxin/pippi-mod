using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;

namespace Pippi.PippiCode.Powers;

public sealed class SeeYouNextTimePower : RareBuff
{
    public override Task BeforeHandDraw(Player player, PlayerChoiceContext choiceContext, ICombatState combatState) =>
        player == Owner.Player ? CreatureCmd.Heal(Owner, Amount) : Task.CompletedTask;
}
