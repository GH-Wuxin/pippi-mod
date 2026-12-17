using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using Pippi.PippiCode.Character;

namespace Pippi.PippiCode.Cards;

public sealed class SliderTick() : PippiCard(0, CardType.Attack, CardRarity.Common, TargetType.AllEnemies)
{
    private const int PeakBonus = 1;

    protected override IEnumerable<DynamicVar> StandardVars =>
        [new PeakDamageVar(5, PeakBonus)];

    protected override Task OnPlay(PlayerChoiceContext context, CardPlay play) =>
        Light ? Character.ChartRules.For(play.Player).Play(context, play) : PlayStandard(context, play);

    private Task PlayStandard(PlayerChoiceContext context, CardPlay play) =>
        PippiCardAttacks.Create(this, play, PeakBonus)
            .TargetingAllOpponents(CombatState!).ExecutePresented(context, this);

    protected override void UpgradeStandard() => DynamicVars.Damage.UpgradeValueBy(3);
}
