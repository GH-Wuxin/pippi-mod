using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;
using Pippi.PippiCode.Character;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using Pippi.PippiCode.Powers;

namespace Pippi.PippiCode.Cards;

public sealed class AiNoSukima() : BeatmapCard(2, CardType.Power, CardRarity.Uncommon, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> StandardVars =>
        [new DynamicVar("Plays", 8), new DynamicVar("Bpm", 5)];

    protected override async Task PlayBeatmap(PlayerChoiceContext context, CardPlay play)
    {
        var power = (AiNoSukimaPower)ModelDb.Power<AiNoSukimaPower>().ToMutable();
        power.Gain = DynamicVars["Bpm"].IntValue;
        await PowerCmd.Apply(context, power, Owner.Creature, DynamicVars["Plays"].BaseValue, Owner.Creature, this);
    }

    protected override void UpgradeStandard()
    {
        EnergyCost.UpgradeBy(-1);
        DynamicVars["Plays"].UpgradeValueBy(4);
        DynamicVars["Bpm"].UpgradeValueBy(3);
    }
}
