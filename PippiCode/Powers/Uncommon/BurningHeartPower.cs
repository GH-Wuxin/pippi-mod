using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using Pippi.PippiCode.Character;

namespace Pippi.PippiCode.Powers;

public sealed class BurningHeartPower : InstancedPippiPower
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("Guard", 5)];
    internal int Guard
    {
        get => DynamicVars["Guard"].IntValue;
        set => DynamicVars["Guard"].BaseValue = value;
    }

    public override async Task AfterCardExhausted(PlayerChoiceContext choiceContext, CardModel card, bool causedByEthereal)
    {
        if (card.Owner.Creature != Owner || !Owner.IsAlive) return;
        Flash();
        int bpm = Owner.GetPowerAmount<BpmPower>();
        await PowerCmd.Apply<BpmPower>(choiceContext, Owner, Amount, Owner, card);
        await CreatureCmd.GainBlock(Owner, Guard, MegaCrit.Sts2.Core.ValueProps.ValueProp.Unpowered, null, fast: true);
        PippiPowerDisplay.Signal(Owner, PowerStyle.BurningHeart, value: Owner.GetPowerAmount<BpmPower>() > bpm ? 2 : 1);
    }
}
