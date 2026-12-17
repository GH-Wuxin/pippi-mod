using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Models;
using Pippi.PippiCode.Character;
using Pippi.PippiCode.Powers;

namespace Pippi.PippiCode.Cards;

public sealed class ScorePush() : PippiCard(0, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    private const int Payment = 50;
    protected override IEnumerable<CardKeyword> StandardKeywords => [CardKeyword.Retain, CardKeyword.Exhaust];
    protected override IEnumerable<DynamicVar> StandardVars => [new DynamicVar("Bpm", 70)];
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        Light ? [HoverTipFactory.FromPower<ComboPower>(), HoverTipFactory.FromPower<BpmPower>()] : [HoverTipFactory.FromPower<ComboPower>(), HoverTipFactory.FromPower<BpmPower>(),
         HoverTipFactory.FromPower<ArtifactPower>()];

    protected override bool IsPlayable => CombatState is null || CurrentCombo >= Payment;
    public override bool ShouldPlay(CardModel card, AutoPlayType autoPlayType) => card != this || IsPlayable;

    protected override Task OnPlay(PlayerChoiceContext context, CardPlay play) =>
        Light ? Character.ChartRules.For(play.Player).Play(context, play) : PlayStandard(context, play);

    private async Task PlayStandard(PlayerChoiceContext context, CardPlay play)
    {
        var self = Owner.Creature;
        // Each resolution pays in full or has no effect. A replay cannot
        // receive rewards for the partial remainder of a previous payment.
        if (PippiFight.For(self) is not { Combo: >= Payment } fight ||
            await fight.LoseCombo(self, Payment) != Payment) return;
        await GainBpm(context, DynamicVars["Bpm"].IntValue);
        await PippiArtifactDisplay.Gain(context, self, this);
    }

    protected override void UpgradeStandard() => DynamicVars["Bpm"].UpgradeValueBy(30);
}
