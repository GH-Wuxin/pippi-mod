using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using Pippi.PippiCode.Character;
using MegaCrit.Sts2.Core.HoverTips;
using Pippi.PippiCode.Powers;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;

namespace Pippi.PippiCode.Cards;

public sealed class FullScreenJump() : PippiCard(2, CardType.Attack, CardRarity.Common, TargetType.AllEnemies)
{
    protected override IEnumerable<DynamicVar> StandardVars => [new PeakDamageVar(20, 5)];
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        Light ? [HoverTipFactory.FromPower<ComboPower>()] : [HoverTipFactory.FromPower<ComboPower>(), HoverTipFactory.FromPower<BpmPower>()];

    protected override Task OnPlay(PlayerChoiceContext context, CardPlay play) =>
        Light ? Character.ChartRules.For(play.Player).Play(context, play) : PlayStandard(context, play);

    private async Task PlayStandard(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        int hits = (Light ? 2 : 1) + (CurrentCombo >= 200 && CurrentBpm >= 200 ? 1 : 0);
        await PippiCardAttacks.Create(this, cardPlay, 5).TargetingAllOpponents(CombatState!)
            .WithHitCount(hits).OnlyPlayAnimOnce().ExecutePresented(choiceContext, this);
    }

    protected override void UpgradeStandard()
    {
        DynamicVars.Damage.UpgradeValueBy(8);
    }
}
