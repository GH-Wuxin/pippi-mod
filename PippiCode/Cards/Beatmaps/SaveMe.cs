using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;
using Pippi.PippiCode.Character;
using Pippi.PippiCode.Powers;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;

namespace Pippi.PippiCode.Cards;

public sealed class SaveMe() : BeatmapCard(0, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    protected override bool IsPlayable => !Light || CombatState is null || ChartRules.CanPay(Owner, 65);
    public override bool ShouldPlay(CardModel card, AutoPlayType mode) => card != this || IsPlayable;
    public override bool GainsBlock => true;

    protected override IEnumerable<CardKeyword> AdditionalKeywords => [CardKeyword.Retain, Delete];
    protected override IEnumerable<DynamicVar> StandardVars => [new GrowthBlockVar(12)];

    protected override async Task PlayBeatmap(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await PippiBalance.GainGrowthBlock(choiceContext, cardPlay, DynamicVars.Block.BaseValue);
    }

    protected override void UpgradeStandard() => DynamicVars.Block.UpgradeValueBy(4);
}
