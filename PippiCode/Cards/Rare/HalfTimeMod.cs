using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;
using Pippi.PippiCode.Powers;
using Pippi.PippiCode.Character;

namespace Pippi.PippiCode.Cards;

public sealed class HalfTimeMod() : PippiModCard(2, CardType.Power, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> StandardVars => [new DynamicVar("Reduction", 8)];

    protected override Task OnPlay(PlayerChoiceContext context, CardPlay play) =>
        Light ? Character.ChartRules.For(play.Player).Play(context, play) : PlayStandard(context, play);

    private Task PlayStandard(PlayerChoiceContext context, CardPlay play) =>
        PowerCmd.Apply<HalfTimeModPower>(context, Owner.Creature,
            DynamicVars[Light ? "Hits" : "Reduction"].BaseValue, Owner.Creature, this);

    protected override void UpgradeStandard() => DynamicVars["Reduction"].UpgradeValueBy(4);
}
