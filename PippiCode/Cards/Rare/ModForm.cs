using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Runs;
using Pippi.PippiCode.Powers;
using Pippi.PippiCode.Character;

namespace Pippi.PippiCode.Cards;

public sealed class ModForm() : PippiCard(2, CardType.Power, CardRarity.Rare, TargetType.Self)
{
    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var power = await PowerCmd.Apply<ModFormPower>(choiceContext, Owner.Creature, !Light && IsUpgraded ? 2 : 1, Owner.Creature, this);
        if (power is null)
            return;

        // The power takes over the choice after the card has started leaving the play pile.
        // Remote players should see its power icon instead of a card node being removed.
        var displayContext = RunManager.Instance.ActionExecutor.CurrentlyRunningAction is PlayCardAction action &&
            action.Player == Owner && action.CardModelId == Id ? action.PlayerChoiceContext : null;
        displayContext?.PushModel(power);
        try
        {
            await power.ChooseMod(choiceContext);
        }
        finally
        {
            displayContext?.PopModel(power);
        }
    }
}
