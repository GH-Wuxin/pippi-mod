using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using Pippi.PippiCode.Powers;

namespace Pippi.PippiCode.Cards;

public sealed class MuscleMemory() : PippiCard(1, CardType.Power, CardRarity.Uncommon, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> StandardVars => [new DynamicVar("Bpm", 40)];
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        Light ? [] : [HoverTipFactory.FromPower<BpmPower>()];

    protected override Task OnPlay(PlayerChoiceContext context, CardPlay play) =>
        Light ? Character.ChartRules.For(play.Player).Play(context, play) : PlayStandard(context, play);

    private Task PlayStandard(PlayerChoiceContext context, CardPlay play) =>
        PowerCmd.Apply<MuscleMemoryPower>(context, Owner.Creature, DynamicVars["Bpm"].BaseValue, Owner.Creature, this);

    protected override void UpgradeStandard() => DynamicVars["Bpm"].UpgradeValueBy(20);
}
