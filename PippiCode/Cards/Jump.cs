using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using Pippi.PippiCode.Character;
using MegaCrit.Sts2.Core.HoverTips;
using Pippi.PippiCode.Powers;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;

namespace Pippi.PippiCode.Cards;

public sealed class Jump() : PippiCard(0, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy)
{
    internal const int LightComboCost = 30;
    protected override bool IsPlayable => CombatState is null || CurrentCombo >= DynamicVars["ComboCost"].IntValue;
    public override bool ShouldPlay(CardModel card, AutoPlayType autoPlayType) => card != this || IsPlayable;
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        Light ? [HoverTipFactory.FromPower<ComboPower>(), HoverTipFactory.FromPower<VulnerablePower>()] : [HoverTipFactory.FromPower<ComboPower>()];
    protected override IEnumerable<DynamicVar> StandardVars =>
        [new DamageVar(30, ValueProp.Move), new DynamicVar("ComboCost", 30)];

    protected override Task OnPlay(PlayerChoiceContext context, CardPlay play) =>
        Light ? ChartRules.For(play.Player).Play(context, play) : PlayStandard(context, play);

    private async Task PlayStandard(PlayerChoiceContext context, CardPlay play)
    {
        if (!await ChartRules.For(Owner).SpendCombo(context, DynamicVars["ComboCost"].IntValue, play)) return;
        await AttackTarget(context, play);
    }

    protected override void UpgradeStandard()
    {
        DynamicVars.Damage.UpgradeValueBy(12);
    }
}
