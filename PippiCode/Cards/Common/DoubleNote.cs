using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using Pippi.PippiCode.Character;
using Pippi.PippiCode.Powers;

namespace Pippi.PippiCode.Cards;

public sealed class DoubleNote() : PippiCard(1, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy)
{
    private const int PeakBonus = 2;

    protected override IEnumerable<DynamicVar> StandardVars =>
        [new PeakDamageVar(12, PeakBonus)];
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        Light ? [HoverTipFactory.FromPower<ComboPower>()] : [];

    protected override Task OnPlay(PlayerChoiceContext context, CardPlay play) =>
        Light ? Character.ChartRules.For(play.Player).Play(context, play) : PlayStandard(context, play);

    private async Task PlayStandard(PlayerChoiceContext context, CardPlay play)
    {
        await PippiCardAttacks.AttackTarget(context, this, play, PeakBonus, hitCount: 2);
    }

    protected override void UpgradeStandard() => DynamicVars.Damage.UpgradeValueBy(5);
}
