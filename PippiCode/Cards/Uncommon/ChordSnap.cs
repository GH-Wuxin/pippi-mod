using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;

namespace Pippi.PippiCode.Cards;

public sealed class ChordSnap() : PippiCard(2, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy)
{
    private const int Scaling = 2;
    protected override IEnumerable<DynamicVar> StandardVars => [new PeakDamageVar(14, Scaling)];

    protected override Task OnPlay(PlayerChoiceContext context, CardPlay play) =>
        Light ? Character.ChartRules.For(play.Player).Play(context, play) : PlayStandard(context, play);

    private Task PlayStandard(PlayerChoiceContext context, CardPlay play)
    {
        ArgumentNullException.ThrowIfNull(play.Target);
        // Snapshot the chosen target before any hit can change its debuffs.
        int extra = play.Target.Powers.Where(p => p.TypeForCurrentAmount == PowerType.Debuff)
            .DistinctBy(p => p.Id).Take(2).Count();
        return PippiCardAttacks.AttackTarget(context, this, play, Scaling, 2 + extra);
    }

    protected override void UpgradeStandard() => DynamicVars.Damage.UpgradeValueBy(4);
}
