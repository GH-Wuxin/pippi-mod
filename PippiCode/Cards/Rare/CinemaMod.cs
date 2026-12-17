using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;
using Pippi.PippiCode.Powers;
using Pippi.PippiCode.Character;

namespace Pippi.PippiCode.Cards;

public sealed class CinemaMod() : PippiModCard(3, CardType.Skill, TargetType.Self)
{
    protected override IEnumerable<CardKeyword> StandardKeywords => [CardKeyword.Exhaust];
    public override bool GainsBlock => true;
    protected override IEnumerable<DynamicVar> StandardVars => [new BlockVar(60, ValueProp.Move)];

    protected override Task OnPlay(PlayerChoiceContext context, CardPlay play) =>
        Light ? Character.ChartRules.For(play.Player).Play(context, play) : PlayStandard(context, play);

    private async Task PlayStandard(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await CreatureCmd.GainBlock(Owner.Creature, DynamicVars.Block, cardPlay);
        if (!Light)
            await PowerCmd.Apply<BarricadePower>(choiceContext, Owner.Creature, 1, Owner.Creature, this);
        else if (!Owner.Creature.HasPower<CinemaLightPower>())
            await PowerCmd.Apply<CinemaLightPower>(choiceContext, Owner.Creature, CinemaLightPower.Limit, Owner.Creature, this);
    }

    protected override void UpgradeStandard() => DynamicVars.Block.UpgradeValueBy(20);
}
