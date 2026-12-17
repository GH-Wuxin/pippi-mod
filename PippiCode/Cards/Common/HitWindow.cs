using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using Pippi.PippiCode.Character;

namespace Pippi.PippiCode.Cards;

public sealed class HitWindow() : PippiCard(1, CardType.Skill, CardRarity.Common, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> StandardVars =>
        [new CardsVar(4)];

    protected override Task OnPlay(PlayerChoiceContext context, CardPlay play) =>
        Light ? Character.ChartRules.For(play.Player).Play(context, play) : PlayStandard(context, play);

    private async Task PlayStandard(PlayerChoiceContext context, CardPlay play)
    {
        await CardPileCmd.Draw(context, DynamicVars.Cards.BaseValue, Owner);
        if (!PippiBalance.IsManual(play) || Owner.PlayerCombatState?.Hand.Cards.Any(card => card != this) != true)
            return;

        var chosen = (await CardSelectCmd.FromHand(context, Owner,
            new CardSelectorPrefs(SelectionScreenPrompt, 0, 1), card => card != this, this)).FirstOrDefault();
        if (chosen is null)
            return;
        chosen.GiveSingleTurnRetain();
        PippiSkillDisplay.MarkRetained(this, chosen);
        PippiSkillDisplay.Confirm(this);
    }

    protected override void UpgradeStandard() => DynamicVars.Cards.UpgradeValueBy(1);
}
