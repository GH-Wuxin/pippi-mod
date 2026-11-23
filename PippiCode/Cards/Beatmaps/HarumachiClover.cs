using Pippi.PippiCode.Character;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using Pippi.PippiCode.Powers;

namespace Pippi.PippiCode.Cards;

public sealed class HarumachiClover() : BeatmapCard(2, CardType.Power, CardRarity.Rare, TargetType.Self)
{
    protected override Task PlayBeatmap(PlayerChoiceContext context, CardPlay play) =>
        PippiBalance.FirstResolution(play)
            ? PowerCmd.Apply<HarumachiCloverPower>(context, Owner.Creature, 4, Owner.Creature, this)
            : Task.CompletedTask;

    protected override void OnUpgrade() => EnergyCost.UpgradeBy(-1);
}
