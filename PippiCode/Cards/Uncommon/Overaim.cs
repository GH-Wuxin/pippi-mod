using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models;
using Pippi.PippiCode.Powers;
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
    protected override IEnumerable<DynamicVar> StandardVars =>
        [new PeakDamageVar(35, 8), new PeakValueVar("Splash", 10, 2), new DynamicVar("Recoil", 5)];
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromPower<VulnerablePower>()];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        ArgumentNullException.ThrowIfNull(cardPlay.Target);
        var target = cardPlay.Target;
        var enemiesToRight = PippiFight.EnemiesFromLeft(CombatState!).SkipWhile(enemy => enemy != target).Skip(1).ToArray();
        await PowerCmd.Apply<VulnerablePower>(choiceContext, target, 1, Owner.Creature, this);
        await PippiCardAttacks.AttackTarget(choiceContext, this, cardPlay, 8);
        var right = enemiesToRight.FirstOrDefault(enemy => enemy.IsHittable);
        await CreatureCmd.Damage(choiceContext, new[] { right ?? Owner.Creature },
            DynamicVars[right is null ? "Recoil" : "Splash"].IntValue + (right is null ? 0 : 2 * PippiBalance.PeakTier(Owner)), ValueProp.Unpowered, Owner.Creature, this, cardPlay);
    }

    protected override void UpgradeStandard()
    {
        DynamicVars.Damage.UpgradeValueBy(15);
        DynamicVars["Splash"].UpgradeValueBy(5);
        DynamicVars["Recoil"].UpgradeValueBy(-2);
    }
}
