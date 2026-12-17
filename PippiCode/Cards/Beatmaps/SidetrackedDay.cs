using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;
using Pippi.PippiCode.Character;

namespace Pippi.PippiCode.Cards;

public sealed class SidetrackedDay() : BeatmapCard(1, CardType.Skill, CardRarity.Rare, TargetType.Self)
{
    public override bool GainsBlock => true;
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        Light ? [] : [HoverTipFactory.FromPower<ArtifactPower>()];
    protected override IEnumerable<DynamicVar> StandardVars => [new BlockVar(16, ValueProp.Move), new DynamicVar("Artifact", 1)];

    protected override async Task PlayBeatmap(PlayerChoiceContext context, CardPlay play)
    {
        await CreatureCmd.GainBlock(Owner.Creature, DynamicVars.Block, play);
        await CreatureCmd.GainBlock(Owner.Creature, DynamicVars.Block, play, fast: true);
        await PippiArtifactDisplay.Gain(context, Owner.Creature, this, DynamicVars["Artifact"].IntValue);
    }

    protected override void UpgradeStandard()
    {
        DynamicVars.Block.UpgradeValueBy(6);
        DynamicVars["Artifact"].UpgradeValueBy(1);
    }
}
