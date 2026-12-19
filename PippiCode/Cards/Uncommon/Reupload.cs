using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using Pippi.PippiCode.Character;

namespace Pippi.PippiCode.Cards;

public sealed class Reupload() : PippiCard(1, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy)
{
    private const int Scaling = 1;
    protected override IEnumerable<DynamicVar> StandardVars => [new PeakDamageVar(12, Scaling)];

    protected override Task OnPlay(PlayerChoiceContext context, CardPlay play) =>
        Light ? Character.ChartRules.For(play.Player).Play(context, play) : PlayStandard(context, play);

    private Task PlayStandard(PlayerChoiceContext context, CardPlay play)
    {
        var exhausted = PileType.Exhaust.GetPile(Owner).Cards;
        int hits = 1 + exhausted.Count;
        return PippiCardAttacks.AttackTarget(context, this, play, Scaling, hits);
    }

    protected override void UpgradeStandard() => DynamicVars.Damage.UpgradeValueBy(4);
}
