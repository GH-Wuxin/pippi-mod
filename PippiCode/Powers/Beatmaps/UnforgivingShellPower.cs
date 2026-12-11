using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;
using Pippi.PippiCode.Character;

namespace Pippi.PippiCode.Powers;

// Native Apply discards zero stacks. Keep one timed instance and show the actual
// HP budget, independent of a player's other Shell or Buffer powers.
public sealed class UnforgivingShellPower : RareBuff
{
    private int _spent;
    private int Limit => LightMode.For(Owner.Player) ? 1 : 0;
    public override int DisplayAmount => IsMutable ? Math.Max(0, Limit - _spent) : 0;
    public override string CustomPackedIconPath => ModelDb.Power<HardenedShellPower>().PackedIconPath;
    public override string CustomBigIconPath => ModelDb.Power<HardenedShellPower>().ResolvedBigIconPath;

    public override decimal ModifyHpLostBeforeOstyLate(Creature target, decimal amount, ValueProp props,
        Creature? dealer, CardModel? cardSource, DamagePreviewTiming timing) =>
        target == Owner && timing != DamagePreviewTiming.Poison ? Math.Min(amount, DisplayAmount) : amount;

    public override Task AfterModifyingHpLostBeforeOsty()
    {
        Flash();
        return Task.CompletedTask;
    }

    public override Task AfterDamageReceived(PlayerChoiceContext context, Creature target, DamageResult result,
        ValueProp props, Creature? dealer, CardModel? cardSource)
    {
        if (target == Owner && result.UnblockedDamage > 0)
        {
            _spent = 1;
            InvokeDisplayAmountChanged();
        }
        return Task.CompletedTask;
    }

    public override Task BeforeSideTurnStart(PlayerChoiceContext context, CombatSide side,
        IReadOnlyList<Creature> participants, ICombatState combatState)
    {
        // Match Hardened Shell's reset on each side turn, including extra turns.
        _spent = 0;
        InvokeDisplayAmountChanged();
        return Task.CompletedTask;
    }

    internal static Task Expire(IEnumerable<Creature> participants)
    {
        // Detach before other start-of-turn powers run. In co-op, an extra turn
        // for a different player must not end this player's protection.
        List<Task>? removals = null;
        foreach (var creature in participants)
            if (creature.GetPower<UnforgivingShellPower>() is { } shell)
                (removals ??= []).Add(PowerCmd.Remove(shell));
        return removals == null ? Task.CompletedTask : Task.WhenAll(removals);
    }
}
