using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;

namespace Pippi.PippiCode.Cards;

public sealed class MyLove() : BeatmapCard(1, CardType.Skill, CardRarity.Rare, TargetType.Self)
{
    public override bool GainsBlock => true;
    protected override IEnumerable<DynamicVar> StandardVars => [new BlockVar(1, ValueProp.Move), new DynamicVar("Times", 15)];

    protected override async Task PlayBeatmap(PlayerChoiceContext context, CardPlay play)
    {
        for (int i = 0; i < DynamicVars["Times"].IntValue; i++)
            await CreatureCmd.GainBlock(Owner.Creature, DynamicVars.Block, play, fast: i != 0);
    }

    protected override void UpgradeStandard() => DynamicVars["Times"].UpgradeValueBy(5);
}
