using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using Pippi.PippiCode.Powers;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;
using Pippi.PippiCode.Character;

namespace Pippi.PippiCode.Cards;

public sealed class FarmPp() : PippiCard(1, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy)
{
    protected override IEnumerable<CardKeyword> StandardKeywords => [Delete];
    protected override IEnumerable<DynamicVar> StandardVars =>
        [new PeakDamageVar(20, 6), new DynamicVar("Pp", 10)];

    protected override Task OnPlay(PlayerChoiceContext context, CardPlay play) =>
        Light ? Character.ChartRules.For(play.Player).Play(context, play) : PlayStandard(context, play);

    private async Task PlayStandard(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        // Reserve the finite reward before a potential killing blow.
        PippiFight? ticket = null;
        if (PippiBalance.FirstResolution(cardPlay) && PippiEconomyClaims.TryClaim(this, "FarmPp"))
        {
            ticket = PippiFight.For(Owner.Creature);
            ticket?.AddFarmPp(DynamicVars["Pp"].IntValue);
        }
        await PippiCardAttacks.AttackTarget(choiceContext, this, cardPlay, 6);
        if (ticket is not null)
            PippiAttackAccents.Show(Owner.Creature, AttackAccent.FarmTicket);
    }

    protected override void UpgradeStandard()
    {
        DynamicVars.Damage.UpgradeValueBy(8);
    }
}
