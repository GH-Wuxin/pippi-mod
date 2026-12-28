using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;
using Pippi.PippiCode.Character;

namespace Pippi.PippiCode.Cards;

public sealed class KiaiTime() : PippiCard(2, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy)
{
    public override CardType Type => Light ? CardType.Skill : base.Type;
    public override TargetType TargetType => Light ? TargetType.Self : base.TargetType;
    protected override IEnumerable<CardKeyword> StandardKeywords => [CardKeyword.Exhaust];
    protected override IEnumerable<DynamicVar> StandardVars =>
        [new DamageVar(18, ValueProp.Move)];

    protected override Task OnPlay(PlayerChoiceContext context, CardPlay play) =>
        Light ? ChartRules.For(play.Player).Play(context, play) : AttackTarget(context, play);

    protected override void UpgradeStandard() => DynamicVars.Damage.UpgradeValueBy(6);
}
