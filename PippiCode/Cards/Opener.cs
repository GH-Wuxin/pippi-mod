using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using Pippi.PippiCode.Character;
using Pippi.PippiCode.Powers;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;

namespace Pippi.PippiCode.Cards;

public sealed class Opener() : PippiCard(0, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> StandardVars =>
        [new PeakDamageVar(7, 3)];

    protected override Task OnPlay(PlayerChoiceContext context, CardPlay play) =>
        Light ? Character.ChartRules.For(play.Player).Play(context, play) : PlayStandard(context, play);

    private async Task PlayStandard(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var combat = CombatState!;
        bool firstAttack = PippiBalance.FirstResolution(cardPlay) && !CombatManager.Instance.History.CardPlaysStarted.Any(entry =>
            !ReferenceEquals(entry.CardPlay, cardPlay) && entry.CardPlay.Player == Owner &&
            entry.CardPlay.Card.Type == CardType.Attack && entry.HappenedThisTurn(combat));

        await PippiCardAttacks.AttackTarget(choiceContext, this, cardPlay, 3, phase: firstAttack ? 1 : 0);
        if (firstAttack && (await CardPileCmd.Draw(choiceContext, 1, Owner)).Any())
            PippiAttackAccents.Show(Owner.Creature, AttackAccent.CardDraw);
    }

    protected override void UpgradeStandard() => DynamicVars.Damage.UpgradeValueBy(3);
}
