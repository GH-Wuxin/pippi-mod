using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;
using Pippi.PippiCode.Powers;
using Pippi.PippiCode.Character;

namespace Pippi.PippiCode.Cards;

public sealed class Stream() : PippiCard(1, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> StandardVars =>
        [new DamageVar(4, ValueProp.Move), new DynamicVar("Hits", 5), new DynamicVar("Combo", 5)];
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromPower<ComboPower>()];

    protected override Task OnPlay(PlayerChoiceContext context, CardPlay play) =>
        CreateAttack(play).Targeting(play.Target!).WithHitCount(DynamicVars["Hits"].IntValue)
            .OnlyPlayAnimOnce().ExecutePresented(context, this);

    public override Task AfterDamageGiven(PlayerChoiceContext context, Creature? dealer, DamageResult result,
        ValueProp props, Creature target, CardModel? source) =>
        source == this && props.IsPoweredAttack() && dealer == Owner.Creature && target.Side != dealer.Side &&
        result.TotalDamage > 0 && dealer.GetPower<ComboPower>() is { } combo
            ? combo.GainCombo(context, DynamicVars["Combo"].IntValue, this) : Task.CompletedTask;

    protected override void UpgradeStandard() => DynamicVars["Hits"].UpgradeValueBy(1);
}
