using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using Pippi.PippiCode.Character;
using Pippi.PippiCode.Powers;

namespace Pippi.PippiCode.Cards;

public sealed class NightcoreMod() : PippiModCard(3, CardType.Skill, TargetType.Self)
{
    protected override IEnumerable<CardKeyword> StandardKeywords => [CardKeyword.Exhaust];
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromPower<BpmPower>()];

    protected override bool IsPlayable => !Light || CombatState == null ||
        ChartRules.CanPay(Owner, DynamicVars["Bpm"].IntValue);
    public override bool ShouldPlay(CardModel card, AutoPlayType autoPlayType) => card != this || IsPlayable;

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        if (Light)
        {
            if (!await ChartRules.For(Owner).SpendBpm(context, this, DynamicVars["Bpm"].IntValue, play)) return;
            await PowerCmd.Apply<NightcoreReservePower>(context, Owner.Creature,
                DynamicVars["ReturnBpm"].IntValue, Owner.Creature, this);
        }
        else await GainBpm(context, 300);
        PippiPowerDisplay.Signal(Owner.Creature, PowerStyle.Nightcore);
    }

    protected override void UpgradeStandard()
    {
        if (!GeneratedByModForm) RemovePrintedExhaust();
    }
}
