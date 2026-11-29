using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using Pippi.PippiCode.Powers;
using Pippi.PippiCode.Character;
using MegaCrit.Sts2.Core.Models;

namespace Pippi.PippiCode.Cards;

public sealed class GalaxyCollapse() : BeatmapCard(3, CardType.Power, CardRarity.Rare, TargetType.Self)
{
    protected override Task PlayBeatmap(PlayerChoiceContext context, CardPlay play) =>
        PowerCmd.Apply<GalaxyCollapsePower>(context, Owner.Creature, 1, Owner.Creature, this);

    protected override void UpgradeStandard() => EnergyCost.UpgradeBy(-2);
}
