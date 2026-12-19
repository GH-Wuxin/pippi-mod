using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using Pippi.PippiCode.Character;
using Pippi.PippiCode.Powers;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;

namespace Pippi.PippiCode.Cards;

public sealed class DeleteBeatmap() : PippiCard(1, CardType.Skill, CardRarity.Common, TargetType.Self)
{
    protected override bool IsPlayable => !Light || CombatState is null ||
        Owner.PlayerCombatState?.Hand.Cards.Any(card => card != this) == true;
    public override bool ShouldPlay(CardModel card, AutoPlayType autoPlayType) => card != this || IsPlayable;
    protected override IEnumerable<DynamicVar> StandardVars =>
        [new CardsVar(2)];

    protected override Task OnPlay(PlayerChoiceContext context, CardPlay play) =>
        Light ? Character.ChartRules.For(play.Player).Play(context, play) : PlayStandard(context, play);

    private async Task PlayStandard(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        foreach (var card in Owner.PlayerCombatState!.Hand.Cards
            .Where(c => c.Type is CardType.Status or CardType.Curse).ToArray())
        {
            if (card.Pile?.Type != PileType.Hand) continue;
            using var visual = PippiSkillDisplay.TrackExhaust(card, SkillStyle.DeleteBeatmap);
            await CardCmd.Exhaust(choiceContext, card);
        }
        await CardPileCmd.Draw(choiceContext, DynamicVars.Cards.BaseValue, Owner);
    }

    protected override void UpgradeStandard()
    {
        DynamicVars.Cards.UpgradeValueBy(1);
    }
}
