using MegaCrit.Sts2.Core.Localization.DynamicVars;
using Pippi.PippiCode.Character;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;

namespace Pippi.PippiCode.Powers;

public sealed class PenDefensePower : InstancedPippiPower
{
    private int _blocked;
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DynamicVar("Hits", 3)];
    protected override string SmartDescriptionLocKey
    {
        get
        {
            DynamicVars["Hits"].BaseValue = TriggerLimit - _blocked;
            return base.SmartDescriptionLocKey;
        }
    }
    private const int TriggerLimit = 1;
    internal int WearCount => 1 + Math.Max(0, TriggerLimit - _blocked);

    public override async Task AfterDamageReceived(PlayerChoiceContext choiceContext, Creature target,
        DamageResult result, ValueProp props, Creature? dealer, CardModel? cardSource)
    {
        if (target != Owner || dealer?.Side != CombatSide.Enemy || !props.IsPoweredAttack() ||
            !result.WasFullyBlocked || result.BlockedDamage <= 0 ||
            _blocked >= TriggerLimit) return;
        if (LightMode.For(Owner.Player)) _blocked++;
        PippiSkillDisplay.SetWear(Owner, SkillStyle.PenDefense, WearCount, reacted: true);
        if (Owner.GetPower<ComboPower>() is { } combo)
            await combo.GainCombo(choiceContext, Amount, cardSource);
        if (_blocked == TriggerLimit) await PowerCmd.Remove(this);
    }

    public override Task BeforeSideTurnStart(PlayerChoiceContext choiceContext, CombatSide side,
        IReadOnlyList<Creature> participants, ICombatState combatState) =>
        participants.Contains(Owner) ? PowerCmd.Remove(this) : Task.CompletedTask;
}
