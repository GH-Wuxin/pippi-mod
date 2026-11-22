using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using Pippi.PippiCode.Character;

namespace Pippi.PippiCode.Cards;

public sealed class Composure() : PippiCard(2, CardType.Power, CardRarity.Rare, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("Bpm", 25), new DynamicVar("Pp", 100)];

    protected override Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        PippiFight.For(Owner.Creature)?.AddCardPp(DynamicVars["Pp"].IntValue);
        return GainBpm(choiceContext, DynamicVars["Bpm"].IntValue);
    }

    protected override void OnUpgrade()
    {
        DynamicVars["Bpm"].UpgradeValueBy(10);
        DynamicVars["Pp"].UpgradeValueBy(50);
    }
}
