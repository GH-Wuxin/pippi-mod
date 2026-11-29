using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;

namespace Pippi.PippiCode.Cards;

public sealed class YomiYori() : BeatmapCard(2, CardType.Attack, CardRarity.Rare, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> StandardVars => [new DamageVar(200, ValueProp.Move)];
    protected override Task PlayBeatmap(PlayerChoiceContext context, CardPlay play) => AttackTarget(context, play);
    protected override void UpgradeStandard() => DynamicVars.Damage.UpgradeValueBy(100);
}
