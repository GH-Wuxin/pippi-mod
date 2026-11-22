using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using Pippi.PippiCode.Powers;

namespace Pippi.PippiCode.Cards;

public sealed class AiNoSukima() : BeatmapCard(2, CardType.Power, CardRarity.Uncommon, TargetType.Self)
{
    protected override Task PlayBeatmap(PlayerChoiceContext context, CardPlay play) =>
        PowerCmd.Apply<AiNoSukimaPower>(context, Owner.Creature, 5, Owner.Creature, this);

    protected override void OnUpgrade() => EnergyCost.UpgradeBy(-1);
}
