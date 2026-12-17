using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models;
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
    protected override IEnumerable<DynamicVar> StandardVars =>
        [new PeakDamageVar(18, 4), new DynamicVar("Combo", 40)];
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        Light ? [] : [HoverTipFactory.FromPower<ComboPower>(), HoverTipFactory.FromPower<VulnerablePower>()];

    protected override Task OnPlay(PlayerChoiceContext context, CardPlay play) =>
        Light ? Character.ChartRules.For(play.Player).Play(context, play) : PlayStandard(context, play);

    private async Task PlayStandard(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var enemies = PippiFight.EnemiesFromLeft(CombatState!).ToArray();
        if (enemies.Length == 0)
            return;
        var left = enemies[0];
        var right = enemies[^1];
        if (left == right)
        {
            await PippiCardAttacks.Create(this, cardPlay, 4).Targeting(left).WithHitCount(2).OnlyPlayAnimOnce()
                .ExecutePresented(choiceContext, this);
            return;
        }

        var first = await PippiCardAttacks.Create(this, cardPlay, 4).Targeting(left).ExecutePresented(choiceContext, this);
        if (!right.IsHittable)
            return;
        var second = await PippiCardAttacks.Create(this, cardPlay, 4).Targeting(right).ExecutePresented(choiceContext, this, phase: 1);
        if (!first.Results.SelectMany(hit => hit).Any(hit => hit.Receiver == left) ||
            !second.Results.SelectMany(hit => hit).Any(hit => hit.Receiver == right))
            return;

        await GainCombo(choiceContext, cardPlay, DynamicVars["Combo"].IntValue);
        await PowerCmd.Apply<VulnerablePower>(choiceContext, new[] { left, right }.Where(enemy => enemy.IsAlive),
            1, Owner.Creature, this);
    }

    protected override void UpgradeStandard()
    {
        DynamicVars.Damage.UpgradeValueBy(6);
        DynamicVars["Combo"].UpgradeValueBy(20);
    }
}
