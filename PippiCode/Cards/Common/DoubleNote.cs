using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using Pippi.PippiCode.Character;
using Pippi.PippiCode.Powers;

namespace Pippi.PippiCode.Cards;

public sealed class DoubleNote() : PippiCard(1, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy)
{
    private const int PeakBonus = 3;

    protected override IEnumerable<DynamicVar> StandardVars =>
        [new PeakDamageVar(15, PeakBonus)];
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.FromPower<ComboPower>()];

    protected override Task OnPlay(PlayerChoiceContext context, CardPlay play) =>
        Light ? Character.ChartRules.For(play.Player).Play(context, play) : PlayStandard(context, play);

    private async Task PlayStandard(PlayerChoiceContext context, CardPlay play)
    {
        int hits = CurrentCombo < 100 ? 2 : 1;
        await PippiCardAttacks.AttackTarget(context, this, play, PeakBonus, hitCount: hits);
    }

    protected override void UpgradeStandard() => DynamicVars.Damage.UpgradeValueBy(5);
}
