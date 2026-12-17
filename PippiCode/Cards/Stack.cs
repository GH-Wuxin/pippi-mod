using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using Pippi.PippiCode.Character;
using Pippi.PippiCode.Powers;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;

namespace Pippi.PippiCode.Cards;

public sealed class Stack() : PippiCard(1, CardType.Skill, CardRarity.Common, TargetType.Self)
{
    private const int BlockPerGain = 2;
    public override bool GainsBlock => true;
    protected override IEnumerable<DynamicVar> StandardVars =>
        [new BlockVar(BlockPerGain, ValueProp.Move), new GrowthBlockVar("FirstBlock", BlockPerGain), new DynamicVar("Times", 4)];

    protected override void AddExtraArgsToDescription(LocString description) =>
        description.Add("HasGrowth", CombatState is not null && PippiBalance.AvailableGrowth(this) > 0);

    protected override Task OnPlay(PlayerChoiceContext context, CardPlay play) =>
        Light ? Character.ChartRules.For(play.Player).Play(context, play) : PlayStandard(context, play);

    private async Task PlayStandard(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        for (int hit = 0; hit < DynamicVars["Times"].IntValue; hit++)
            await PippiBalance.GainGrowthBlock(choiceContext, cardPlay, DynamicVars.Block.BaseValue);
    }

    protected override void UpgradeStandard() => DynamicVars["Times"].UpgradeValueBy(1);
}
