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
    protected override bool IsPlayable => !Light || CombatState is null || CurrentCombo >= 150;
    public override bool ShouldPlay(CardModel card, AutoPlayType mode) => card != this || IsPlayable;
    protected override IEnumerable<DynamicVar> StandardVars =>
        [new PeakDamageVar(18, 4)];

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
                .ExecutePresented(choiceContext, this, target: left);
            return;
        }

        await PippiCardAttacks.Create(this, cardPlay, 4).Targeting(left).ExecutePresented(choiceContext, this, target: left);
        if (!right.IsHittable)
            return;
        await PippiCardAttacks.Create(this, cardPlay, 4).Targeting(right).ExecutePresented(choiceContext, this, phase: 1, target: right);
    }

    protected override void UpgradeStandard()
    {
        DynamicVars.Damage.UpgradeValueBy(6);
    }
}
