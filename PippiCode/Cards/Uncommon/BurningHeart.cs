using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;
using Pippi.PippiCode.Character;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using Pippi.PippiCode.Powers;

namespace Pippi.PippiCode.Cards;

public sealed class BurningHeart() : PippiCard(1, CardType.Power, CardRarity.Uncommon, TargetType.Self)
{
    public override bool GainsBlock => true;

    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromPower<BpmPower>()];

    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DynamicVar("Bpm", 30), new DynamicVar("Combo", 20), new GrowthBlockVar(12)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await PippiBalance.GainGrowthBlock(choiceContext, cardPlay, DynamicVars.Block.BaseValue);
        if (!PippiBalance.FirstResolution(cardPlay))
            return;
        if (await PowerCmd.Apply<BurningHeartPower>(choiceContext, Owner.Creature, DynamicVars["Bpm"].IntValue, Owner.Creature, this) is { } power)
            power.ComboPerExhaust = DynamicVars["Combo"].IntValue;
    }

    protected override void OnUpgrade()
    {
        DynamicVars["Bpm"].UpgradeValueBy(10);
        DynamicVars["Combo"].UpgradeValueBy(10);
    }
}
