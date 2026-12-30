using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;

namespace Pippi.PippiCode.Powers;

public sealed class ComboDividendPower : InstancedPippiPower
{
    public override string CustomPackedIconPath => ModelDb.Power<BreakGuardPower>().CustomPackedIconPath;
    public override string CustomBigIconPath => ModelDb.Power<BreakGuardPower>().CustomBigIconPath;
    private int _remainder;
    private int _pending;
    internal static async Task Lost(Creature actor, int lost, bool defer = false)
    {
        if (lost <= 0 || actor.Player is not { PlayerCombatState: { } state } owner) return;
        foreach (var power in actor.Powers.OfType<ComboDividendPower>().ToArray())
        {
            if (power.Amount <= 0 || !SpinnerPause.Active(power)) continue;
            int earned = (power._remainder + lost) / power.Amount;
            power._remainder = (power._remainder + lost) % power.Amount;
            if (earned == 0) continue;
            if (defer || actor.CombatState?.CurrentSide == CombatSide.Enemy ||
                state.Phase is PlayerTurnPhase.End or PlayerTurnPhase.AutoPostPlay)
                power._pending += earned;
            else
            {
                power.Flash();
                await PlayerCmd.GainEnergy(earned,owner);
            }
        }
    }

    public override async Task AfterEnergyReset(Player player)
    {
        if (Owner.Player != player || _pending == 0) return;
        int energy = _pending;
        _pending = 0;
        Flash();
        await PlayerCmd.GainEnergy(energy,player);
    }
}

public sealed class SaveMePower : PippiPower
{
    public override string CustomPackedIconPath => ModelDb.Power<EndingSpikePower>().CustomPackedIconPath;
    public override string CustomBigIconPath => ModelDb.Power<EndingSpikePower>().CustomBigIconPath;
    public override PowerType Type => PowerType.Debuff;
    public override PowerStackType StackType => PowerStackType.Single;
    private bool _active;
    public override Task BeforeSideTurnStart(PlayerChoiceContext ctx, CombatSide side,
        IReadOnlyList<Creature> participants, ICombatState combat)
    {
        if (side == CombatSide.Player && participants.Contains(Owner)) _active = true;
        return Task.CompletedTask;
    }
    public override bool ShouldPlay(CardModel card, AutoPlayType type) =>
        !_active || card.Owner != Owner.Player || card.Type != CardType.Skill;
    public override Task AfterSideTurnEnd(PlayerChoiceContext ctx, CombatSide side, IEnumerable<Creature> participants) =>
        _active && side == CombatSide.Player && participants.Contains(Owner) ? PowerCmd.Remove(this) : Task.CompletedTask;
}
