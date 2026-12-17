using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using Pippi.PippiCode.Character;
using Pippi.PippiCode.Powers;

namespace Pippi.PippiCode.Cards;

public sealed class CrossScreen() : PippiCard(1, CardType.Attack, CardRarity.Common, TargetType.AllEnemies)
{
    private const int PeakBonus = 2;

    protected override IEnumerable<DynamicVar> StandardVars =>
        [new PeakDamageVar(9, PeakBonus), new DynamicVar("Combo", 20)];
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        Light ? [] : [HoverTipFactory.FromPower<ComboPower>()];

    protected override Task OnPlay(PlayerChoiceContext context, CardPlay play) =>
        Light ? Character.ChartRules.For(play.Player).Play(context, play) : PlayStandard(context, play);

    private async Task PlayStandard(PlayerChoiceContext context, CardPlay play)
    {
        var attack = await PippiCardAttacks.Create(this, play, PeakBonus)
            .TargetingAllOpponents(CombatState!).ExecutePresented(context, this);
        int targets = attack.Results.SelectMany(group => group).Select(hit => hit.Receiver)
            .Where(enemy => enemy.Side != Owner.Creature.Side).Distinct().Count();
        if (targets > 0)
            await GainCombo(context, play, targets * DynamicVars["Combo"].IntValue);
    }

    protected override void UpgradeStandard()
    {
        DynamicVars.Damage.UpgradeValueBy(3);
        DynamicVars["Combo"].UpgradeValueBy(5);
    }
}
