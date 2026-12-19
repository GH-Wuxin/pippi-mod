using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using Pippi.PippiCode.Character;
using Pippi.PippiCode.Powers;

namespace Pippi.PippiCode.Cards;

public sealed class TempoBrake() : PippiCard(1, CardType.Skill, CardRarity.Common, TargetType.Self)
{
    protected override bool IsPlayable => Light || CombatState is null || ChartRules.CanPay(Owner, DynamicVars["Bpm"].IntValue);
    public override bool ShouldPlay(CardModel card, AutoPlayType autoPlayType) => card != this || IsPlayable;
    public override bool GainsBlock => true;
    protected override IEnumerable<DynamicVar> StandardVars =>
        [new GrowthBlockVar(22), new DynamicVar("Bpm", 20)];
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.FromPower<BpmPower>()];

    protected override Task OnPlay(PlayerChoiceContext context, CardPlay play) =>
        Light ? Character.ChartRules.For(play.Player).Play(context, play) : PlayStandard(context, play);

    private async Task PlayStandard(PlayerChoiceContext context, CardPlay play)
    {
        if (!await ChartRules.For(Owner).SpendBpm(context, this, DynamicVars["Bpm"].IntValue, play)) return;
        await PippiBalance.GainGrowthBlock(context, play, DynamicVars.Block.BaseValue);
    }

    protected override void UpgradeStandard() => DynamicVars.Block.UpgradeValueBy(8);
}
