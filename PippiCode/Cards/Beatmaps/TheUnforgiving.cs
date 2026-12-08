using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using Pippi.PippiCode.Powers;

namespace Pippi.PippiCode.Cards;

public sealed class TheUnforgiving() : BeatmapCard(2, CardType.Skill, CardRarity.Rare, TargetType.Self)
{
    protected override IEnumerable<CardKeyword> AdditionalKeywords => [CardKeyword.Retain, Delete];
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromPower<UnforgivingShellPower>()];

    protected override async Task PlayBeatmap(PlayerChoiceContext context, CardPlay play)
    {
        if (!Owner.Creature.HasPower<UnforgivingShellPower>())
            await PowerCmd.Apply<UnforgivingShellPower>(context, Owner.Creature, 1, Owner.Creature, this, silent: true);
        if (play.IsFirstInSeries)
            PlayerCmd.EndTurn(Owner, canBackOut: false);
    }

    protected override void UpgradeStandard() => EnergyCost.UpgradeBy(-1);
}
