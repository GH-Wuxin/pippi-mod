using Pippi.PippiCode.Character;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;

namespace Pippi.PippiCode.Powers;

public sealed class HalfTimeModPower : RareBuff
{
    private const int LightReduction = 8;
    private int _hitsUsed;
    private bool Light => LightMode.For(Owner.Player);

    public override int DisplayAmount => IsMutable && Light ? Math.Max(0, Amount - _hitsUsed) : base.DisplayAmount;

    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DynamicVar("Hits", 0), new DynamicVar("Reduction", LightReduction)];

    protected override string SmartDescriptionLocKey
    {
        get
        {
            if (IsMutable && Light)
                DynamicVars["Hits"].BaseValue = Amount;
            return base.SmartDescriptionLocKey;
        }
    }

    public override Task AfterModifyingDamageAmount(CardModel? cardSource)
    {
        if (Light)
        {
            _hitsUsed++;
            InvokeDisplayAmountChanged();
        }
        PippiPowerDisplay.Signal(Owner, PowerStyle.HalfTime);
        return Task.CompletedTask;
    }

    public override Task BeforeSideTurnStart(PlayerChoiceContext context, CombatSide side,
        IReadOnlyList<Creature> participants, ICombatState combatState)
    {
        if (_hitsUsed != 0 && participants.Contains(Owner))
        {
            _hitsUsed = 0;
            InvokeDisplayAmountChanged();
        }
        return Task.CompletedTask;
    }

    public override decimal ModifyDamageMultiplicativeLate(Creature? target, decimal amount, ValueProp props,
        Creature? dealer, CardModel? cardSource, CardPlay? cardPlay)
    {
        if (target != Owner || amount <= 0)
            return 1;
        bool light = Light;
        if (light && (dealer?.Side != CombatSide.Enemy || !props.IsPoweredAttack() || _hitsUsed >= Amount))
            return 1;

        decimal multiplier = Math.Max(0, amount - (light ? LightReduction : Amount)) / amount;
        // The game truncates resolved damage. Round up at decimal precision to keep an exact flat reduction.
        return light ? Math.Round(multiplier, 24, MidpointRounding.ToPositiveInfinity) : multiplier;
    }
}
