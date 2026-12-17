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
    public override bool GainsBlock => true;
    protected override IEnumerable<DynamicVar> StandardVars =>
        [new GrowthBlockVar(20), new DynamicVar("Bpm", 20)];
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.FromPower<BpmPower>()];

    protected override Task OnPlay(PlayerChoiceContext context, CardPlay play) =>
        Light ? Character.ChartRules.For(play.Player).Play(context, play) : PlayStandard(context, play);

    private async Task PlayStandard(PlayerChoiceContext context, CardPlay play)
    {
        if (Owner.Creature.GetPower<BpmPower>() is { Amount: > 1 } bpm)
        {
            int loss = Math.Min(bpm.Amount - 1, DynamicVars["Bpm"].IntValue);
            await PowerCmd.ModifyAmount(context, bpm, -loss, Owner.Creature, this);
        }
        await PippiBalance.GainGrowthBlock(context, play, DynamicVars.Block.BaseValue);
    }

    protected override void UpgradeStandard() => DynamicVars.Block.UpgradeValueBy(7);
}
