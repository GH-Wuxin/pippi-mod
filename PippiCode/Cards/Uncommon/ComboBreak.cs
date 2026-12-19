using Pippi.PippiCode.Character;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using Pippi.PippiCode.Powers;

namespace Pippi.PippiCode.Cards;

public sealed class ComboBreak() : PippiCard(1, CardType.Power, CardRarity.Uncommon, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> StandardVars =>
        [new DynamicVar("Guard", 15)];

    protected override Task OnPlay(PlayerChoiceContext context, CardPlay play) =>
        Light ? ChartRules.For(play.Player).Play(context, play) : PlayStandard(context, play);

    private async Task PlayStandard(PlayerChoiceContext context, CardPlay play)
    {
        await PowerCmd.Apply<BreakGuardPower>(context, Owner.Creature, DynamicVars["Guard"].BaseValue, Owner.Creature, this);
    }

    protected override void UpgradeStandard() => DynamicVars["Guard"].UpgradeValueBy(7);
}
