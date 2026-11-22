using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;

namespace Pippi.PippiCode.Cards;

public sealed class RepeatSlider() : PippiCard(1, CardType.Attack, CardRarity.Common, TargetType.AllEnemies)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DamageVar(1, ValueProp.Move), new DynamicVar("Hits", 4)];

    protected override Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay) =>
        CreateAttack(cardPlay).TargetingAllOpponents(CombatState!)
            .WithHitCount(DynamicVars["Hits"].IntValue).OnlyPlayAnimOnce().Execute(choiceContext);

    protected override void OnUpgrade() => DynamicVars["Hits"].UpgradeValueBy(1);
}
