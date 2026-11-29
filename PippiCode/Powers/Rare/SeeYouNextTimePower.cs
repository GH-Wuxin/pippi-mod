using Pippi.PippiCode.Character;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.Localization.DynamicVars;

namespace Pippi.PippiCode.Powers;

public sealed class SeeYouNextTimePower : RareBuff
{
    private int HealPerTurn => LightMode.For(Owner.Player) ? 2 : Amount >= 2 ? 4 : 3;
    private int TotalHealing => LightMode.For(Owner.Player) ? (Amount >= 2 ? 11 : 9) : (Amount >= 2 ? 33 : 24);
    internal int VisualRemaining
    {
        get
        {
            if (Owner.Player is not { } player)
                return -1;
            var state = RareCombatState.For(player);
            return state.RecoverySpent < TotalHealing && state.RecoveryTurnsLeft > 0 ? state.RecoveryTurnsLeft : -1;
        }
    }

    public override PowerStackType StackType => PowerStackType.Single;
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DynamicVar("Recovery", 3), new DynamicVar("Turns", 6), new DynamicVar("Remaining", 18)];

    protected override string SmartDescriptionLocKey
    {
        get
        {
            if (IsMutable && Owner?.Player is { PlayerCombatState: not null } player && Owner.CombatState is not null)
            {
                var state = RareCombatState.For(player);
                DynamicVars["Recovery"].BaseValue = HealPerTurn;
                DynamicVars["Turns"].BaseValue = state.RecoveryTurnsLeft;
                DynamicVars["Remaining"].BaseValue = Math.Min(state.RecoveryTurnsLeft * HealPerTurn,
                    Math.Max(0, TotalHealing - state.RecoverySpent));
            }
            return base.SmartDescriptionLocKey;
        }
    }

    public override async Task BeforeHandDraw(Player player, PlayerChoiceContext choiceContext, ICombatState combatState)
    {
        if (player != Owner.Player || Owner.IsDead)
            return;
        var state = RareCombatState.For(player);
        int turn = player.PlayerCombatState!.TurnNumber;
        if (!state.RecoveryStarted || state.RecoveryTurnsLeft <= 0 || turn <= state.RecoveryStartedOn ||
            state.RecoveryLastTurn == turn)
            return;
        state.RecoveryLastTurn = turn;
        state.RecoveryTurnsLeft--;
        int amount = Math.Min(HealPerTurn, TotalHealing - state.RecoverySpent);
        if (amount > 0)
        {
            state.RecoverySpent += amount;
            int hp = Owner.CurrentHp;
            await CreatureCmd.Heal(Owner, amount);
            if (Owner.CurrentHp > hp)
                PippiPowerDisplay.Signal(Owner, PowerStyle.SeeYouNextTime);
        }
        PippiPowerDisplay.Refresh(Owner);
    }
}
