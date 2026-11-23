using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.ValueProps;

namespace Pippi.PippiCode.Powers;

public sealed class RestSliderPower : TurnLimitedPippiPower
{
    private bool _drawNextTurn;
    protected override string SmartDescriptionLocKey => Amount < 20 ? base.SmartDescriptionLocKey : Id.Entry + ".upgradedDescription";

    // Only natural end-turn decay calls this; active BPM payments do not trigger it.
    internal async Task OnNaturalDecay(PlayerChoiceContext choiceContext, int before, int after)
    {
        if (after >= before || !CommonCardBudget.TryUseTurn(Owner, "RestSlider", 1))
            return;
        int block = Owner.Powers.OfType<RestSliderPower>().Select(power => power.Amount).DefaultIfEmpty(Amount).Max();
        _drawNextTurn |= (before >= 200 && after < 200) || (before >= 300 && after < 300);
        Flash();
        await CreatureCmd.GainBlock(Owner, block, ValueProp.Unpowered, null);
    }

    public override async Task BeforeHandDraw(Player player, PlayerChoiceContext choiceContext, ICombatState combatState)
    {
        if (player != Owner.Player || !_drawNextTurn)
            return;
        _drawNextTurn = false;
        await CardPileCmd.Draw(choiceContext, 2, player);
    }
}
