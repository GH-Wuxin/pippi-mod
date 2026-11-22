using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models.Powers;
using Pippi.PippiCode.Character;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;

namespace Pippi.PippiCode.Cards;

public sealed class Overaim() : PippiCard(2, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DamageVar(20, ValueProp.Move), new DynamicVar("Splash", 5), new DynamicVar("Recoil", 5)];
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromPower<VulnerablePower>()];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        ArgumentNullException.ThrowIfNull(cardPlay.Target);
        var target = cardPlay.Target;
        var enemiesToRight = PippiFight.EnemiesFromLeft(CombatState!).SkipWhile(enemy => enemy != target).Skip(1).ToArray();
        await PowerCmd.Apply<VulnerablePower>(choiceContext, target, 1, Owner.Creature, this);
        await AttackTarget(choiceContext, cardPlay);
        var right = enemiesToRight.FirstOrDefault(enemy => enemy.IsHittable);
        await CreatureCmd.Damage(choiceContext, new[] { right ?? Owner.Creature },
            DynamicVars[right is null ? "Recoil" : "Splash"].IntValue, ValueProp.Unpowered, Owner.Creature, this, cardPlay);
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(10);
        DynamicVars["Splash"].UpgradeValueBy(3);
        DynamicVars["Recoil"].UpgradeValueBy(-2);
    }
}
