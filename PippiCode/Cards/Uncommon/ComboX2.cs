using Pippi.PippiCode.Character;
using Pippi.PippiCode.Powers;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;

namespace Pippi.PippiCode.Cards;

public sealed class ComboX2() : PippiCard(1, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy)
{
    public override CardType Type => Light ? CardType.Skill : base.Type;
    public override TargetType TargetType => Light ? TargetType.Self : base.TargetType;
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromPower<ComboPower>()];
    protected override IEnumerable<DynamicVar> StandardVars => Light ? [] :
        [new DamageVar(18, ValueProp.Move)];

    protected override Task OnPlay(PlayerChoiceContext context, CardPlay play) =>
        Light ? ChartRules.For(play.Player).Play(context, play) : PlayStandard(context, play);

    private async Task PlayStandard(PlayerChoiceContext context, CardPlay play)
    {
        await AttackTarget(context, play);
        if (Owner.PlayerCombatState is { } state && Owner.Creature.GetPower<ComboPower>() is { } combo)
        {
            var turn = PippiTurnBonuses.For(state);
            int refund = turn.RefundableCombo;
            turn.RefundableCombo = 0;
            await combo.AddCombo(context, refund, this, refund: true);
        }
        if (play.Target?.IsHittable == true) await AttackTarget(context, play);
    }

    protected override void UpgradeStandard() => DynamicVars.Damage.UpgradeValueBy(7);
}
