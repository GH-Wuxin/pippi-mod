using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models.Powers;
using Pippi.PippiCode.Character;
using Pippi.PippiCode.Powers;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;

namespace Pippi.PippiCode.Cards;

public sealed class SideToSide() : PippiCard(1, CardType.Attack, CardRarity.Uncommon, TargetType.AllEnemies)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DamageVar(15, ValueProp.Move), new DynamicVar("Combo", 30)];
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.FromPower<ComboPower>(), HoverTipFactory.FromPower<VulnerablePower>()];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var enemies = PippiFight.EnemiesFromLeft(CombatState!).ToArray();
        if (enemies.Length == 0)
            return;
        var left = enemies[0];
        var right = enemies[^1];
        if (left == right)
        {
            await CreateAttack(cardPlay).Targeting(left).WithHitCount(2).OnlyPlayAnimOnce().Execute(choiceContext);
            return;
        }

        var first = await CreateAttack(cardPlay).Targeting(left).Execute(choiceContext);
        if (!right.IsHittable)
            return;
        var second = await CreateAttack(cardPlay).Targeting(right).Execute(choiceContext);
        if (!first.Results.SelectMany(hit => hit).Any(hit => hit.Receiver == left) ||
            !second.Results.SelectMany(hit => hit).Any(hit => hit.Receiver == right))
            return;

        await GainCombo(choiceContext, cardPlay, DynamicVars["Combo"].IntValue);
        await PowerCmd.Apply<VulnerablePower>(choiceContext, new[] { left, right }.Where(enemy => enemy.IsAlive),
            1, Owner.Creature, this);
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(3);
        DynamicVars["Combo"].UpgradeValueBy(10);
    }
}
