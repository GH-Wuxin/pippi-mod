using Pippi.PippiCode.Character;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using Pippi.PippiCode.Powers;

namespace Pippi.PippiCode.Cards;

public sealed class BurningHeart() : PippiCard(1, CardType.Power, CardRarity.Uncommon, TargetType.Self)
{
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        Light ? [] : [HoverTipFactory.FromPower<BpmPower>()];
    protected override IEnumerable<DynamicVar> StandardVars =>
        [new DynamicVar("Bpm", 20), new DynamicVar("Guard", 5)];

    protected override Task OnPlay(PlayerChoiceContext context, CardPlay play) =>
        Light ? ChartRules.For(play.Player).Play(context, play) : PlayStandard(context, play);

    private async Task PlayStandard(PlayerChoiceContext context, CardPlay play)
    {
        if (await PowerCmd.Apply<BurningHeartPower>(context, Owner.Creature, DynamicVars["Bpm"].IntValue, Owner.Creature, this) is { } power)
            power.Guard = DynamicVars["Guard"].IntValue;
    }

    protected override void UpgradeStandard()
    {
        DynamicVars["Bpm"].UpgradeValueBy(10);
        DynamicVars["Guard"].UpgradeValueBy(2);
    }
}
