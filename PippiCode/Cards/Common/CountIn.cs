using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.Powers;
using Pippi.PippiCode.Character;

namespace Pippi.PippiCode.Cards;

public sealed class CountIn() : PippiCard(1, CardType.Skill, CardRarity.Common, TargetType.Self)
{
    public override bool GainsBlock => true;
    protected override IEnumerable<DynamicVar> StandardVars =>
        [new GrowthBlockVar(12), new CardsVar(2)];

    protected override Task OnPlay(PlayerChoiceContext context, CardPlay play) =>
        Light ? Character.ChartRules.For(play.Player).Play(context, play) : PlayStandard(context, play);

    private async Task PlayStandard(PlayerChoiceContext context, CardPlay play)
    {
        await PippiBalance.GainGrowthBlock(context, play, DynamicVars.Block.BaseValue);
        await PowerCmd.Apply<DrawCardsNextTurnPower>(context, Owner.Creature,
            DynamicVars.Cards.BaseValue, Owner.Creature, this);
    }

    protected override void UpgradeStandard()
    {
        DynamicVars.Block.UpgradeValueBy(4);
        DynamicVars.Cards.UpgradeValueBy(1);
    }
}
