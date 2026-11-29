using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using Pippi.PippiCode.Powers;

namespace Pippi.PippiCode.Cards;

public sealed class EasyMod() : PippiModCard(2, CardType.Power, TargetType.Self)
{
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromPower<EasyModPower>()];

    protected override Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay) =>
        PowerCmd.Apply<EasyModPower>(choiceContext, Owner.Creature, Light ? 1 : 2, Owner.Creature, this);

    protected override void UpgradeStandard() => EnergyCost.UpgradeBy(-1);
}
