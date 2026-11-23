using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;
using Pippi.PippiCode.Powers;

namespace Pippi.PippiCode.Cards;

public sealed class TheBigBlack() : BeatmapCard(3, CardType.Attack, CardRarity.Rare, TargetType.AllEnemies)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DamageVar(6, ValueProp.Move), new DynamicVar("Hits", 15)];

    protected override Task PlayBeatmap(PlayerChoiceContext context, CardPlay play) =>
        CreateAttack(play).TargetingAllOpponents(CombatState!).WithHitCount(DynamicVars["Hits"].IntValue)
            .OnlyPlayAnimOnce().Execute(context);

    public override Task AfterDamageGiven(PlayerChoiceContext choiceContext, Creature? dealer, DamageResult result,
        ValueProp props, Creature target, CardModel? cardSource) =>
        cardSource == this && !IsDupe && CurrentPlayIndex == 0 && props.IsPoweredAttack() && dealer == Owner.Creature && target.Side != dealer.Side &&
        result.TotalDamage > 0 && dealer.GetPower<ComboPower>() is { } combo
            ? combo.GainCombo(choiceContext, 5, this) : Task.CompletedTask;

    protected override void OnUpgrade() => DynamicVars["Hits"].UpgradeValueBy(5);
}
