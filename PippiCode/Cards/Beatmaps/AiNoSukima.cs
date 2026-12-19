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

public sealed class AiNoSukima() : BeatmapCard(1, CardType.Power, CardRarity.Uncommon, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> StandardVars =>
        [new DynamicVar("Bpm", 5)];

    protected override async Task PlayBeatmap(PlayerChoiceContext context, CardPlay play)
    {
        await PowerCmd.Apply<AiNoSukimaPower>(context, Owner.Creature, DynamicVars["Bpm"].BaseValue, Owner.Creature, this);
    }

    protected override void UpgradeStandard()
    {
        DynamicVars["Bpm"].UpgradeValueBy(3);
    }
}
