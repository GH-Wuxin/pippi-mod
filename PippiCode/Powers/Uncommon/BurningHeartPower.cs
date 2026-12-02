using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using Pippi.PippiCode.Character;

namespace Pippi.PippiCode.Powers;

public sealed class BurningHeartPower : TurnLimitedPippiPower
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("Combo", 20)];
    internal int ComboPerExhaust
    {
        get => DynamicVars["Combo"].IntValue;
        set => DynamicVars["Combo"].BaseValue = value;
    }

    public override async Task AfterCardExhausted(PlayerChoiceContext choiceContext, CardModel card, bool causedByEthereal)
    {
        if (card.Owner.Creature.Side != Owner.Side || !CommonCardBudget.IsBest(this) ||
            !CommonCardBudget.TryUseTurn(Owner, "BurningHeart", LightMode.For(Owner.Player) ? 1 : 2))
            return;
        Flash();
        int bpm = Owner.GetPowerAmount<BpmPower>();
        using var showOnFigure = PippiPowerDisplay.DuringBodyBuffAnimation(Owner);
        await PowerCmd.Apply<BpmPower>(choiceContext, Owner, Amount, Owner, card);
        if (Owner.GetPower<ComboPower>() is { } combo)
            await combo.GainCombo(choiceContext, ComboPerExhaust, card);
        PippiPowerDisplay.Signal(Owner, PowerStyle.BurningHeart, value: Owner.GetPowerAmount<BpmPower>() > bpm ? 2 : 1);
    }
}
