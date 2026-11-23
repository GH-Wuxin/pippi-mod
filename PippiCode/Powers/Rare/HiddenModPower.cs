using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.Localization.DynamicVars;

namespace Pippi.PippiCode.Powers;

public sealed class HiddenModPower : RareBuff
{
    public override PowerStackType StackType => PowerStackType.Single;
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("TurnsUntil", 2)];

    protected override string SmartDescriptionLocKey
    {
        get
        {
            if (IsMutable && Owner?.Player?.PlayerCombatState is { } combat && Owner.CombatState is not null)
            {
                int start = RareCombatState.For(Owner.Player).HiddenStartedOn ?? combat.TurnNumber;
                DynamicVars["TurnsUntil"].BaseValue = 2 - Math.Max(0, combat.TurnNumber - start) % 2;
            }
            return base.SmartDescriptionLocKey;
        }
    }

    public override Task BeforeSideTurnStart(PlayerChoiceContext choiceContext, CombatSide side,
        IReadOnlyList<Creature> participants, ICombatState combatState)
    {
        if (!participants.Contains(Owner))
            return Task.CompletedTask;
        var state = RareCombatState.For(Owner.Player!);
        int turn = Owner.Player!.PlayerCombatState!.TurnNumber;
        if (state.HiddenStartedOn is not { } start || turn <= start || (turn - start) % 2 != 0 ||
            state.HiddenLastGrant == turn)
            return Task.CompletedTask;
        state.HiddenLastGrant = turn;
        return PowerCmd.Apply<IntangiblePower>(choiceContext, Owner, 1, Owner, null);
    }
}
