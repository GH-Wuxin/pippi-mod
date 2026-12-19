using Pippi.PippiCode.Character;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using Pippi.PippiCode.Powers;

namespace Pippi.PippiCode.Cards;

public sealed class FreedomDive() : BeatmapCard(3, CardType.Power, CardRarity.Rare, TargetType.Self)
{
    protected override async Task PlayBeatmap(PlayerChoiceContext context, CardPlay play)
    {
        await PowerCmd.Apply<FreedomDivePower>(context, Owner.Creature, 1, Owner.Creature, this);
        int current = Owner.Creature.GetPower<BpmPower>()?.Amount ?? BpmPower.StartingBpm;
        if (current < FreedomDivePower.Floor)
            await GainBpm(context, FreedomDivePower.Floor - current);
    }

    protected override void UpgradeStandard() => EnergyCost.UpgradeBy(-1);
}
