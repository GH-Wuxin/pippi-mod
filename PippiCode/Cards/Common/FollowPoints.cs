using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using Pippi.PippiCode.Character;

namespace Pippi.PippiCode.Cards;

public sealed class FollowPoints() : PippiCard(1, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy)
{
    private const int PeakBonus = 3;

    protected override IEnumerable<DynamicVar> StandardVars =>
        [new PeakDamageVar(14, PeakBonus), new CardsVar(1)];

    protected override Task OnPlay(PlayerChoiceContext context, CardPlay play) =>
        Light ? Character.ChartRules.For(play.Player).Play(context, play) : PlayStandard(context, play);

    private async Task PlayStandard(PlayerChoiceContext context, CardPlay play)
    {
        await PippiCardAttacks.AttackTarget(context, this, play, PeakBonus);
        if ((await CardPileCmd.Draw(context, DynamicVars.Cards.BaseValue, Owner)).Any())
            PippiAttackAccents.Show(Owner.Creature, AttackAccent.CardDraw);
    }

    protected override void UpgradeStandard() => DynamicVars.Damage.UpgradeValueBy(5);
}
