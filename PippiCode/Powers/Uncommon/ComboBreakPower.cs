using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;
using Pippi.PippiCode.Character;

namespace Pippi.PippiCode.Powers;

public sealed class ComboBreakPower : InstancedPippiPower
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("Pp", 25)];
    internal int RewardPp
    {
        get => DynamicVars["Pp"].IntValue;
        set => DynamicVars["Pp"].BaseValue = value;
    }
    private bool _triggered;

    public override async Task AfterDamageReceived(PlayerChoiceContext choiceContext, Creature target, DamageResult result,
        ValueProp props, Creature? dealer, CardModel? cardSource)
    {
        if (_triggered || target != Owner || result.Receiver != Owner || dealer?.Side != CombatSide.Enemy ||
            !props.IsPoweredAttack() || result.UnblockedDamage <= 0)
            return;
        _triggered = true;
        Flash();
        PippiFight.For(Owner)?.AddCardPp(RewardPp);
        await CreatureCmd.GainBlock(Owner, Amount, ValueProp.Unpowered, null);
        await PowerCmd.Remove(this);
    }
}
