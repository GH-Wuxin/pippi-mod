using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using Pippi.PippiCode.Character;

namespace Pippi.PippiCode.Cards;

public sealed class ChordSnap() : PippiCard(2, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy)
{
    private const int Scaling = 2;
    protected override IEnumerable<DynamicVar> StandardVars => [new PeakDamageVar(14, Scaling), new TargetDebuffs()];

    // CardModel.CurrentTarget is assigned on play. The preview callback also
    // sees the enemy under the cursor before the player commits.
    private sealed class TargetDebuffs() : DynamicVar("TargetDebuffs", -1)
    {
        public override void UpdateCardPreview(CardModel card, CardPreviewMode mode, Creature? target, bool hooks)
        {
            PreviewValue = target is { IsHittable: true } ? ChartRules.DistinctDebuffs(target) : -1;
        }
    }

    internal bool Aiming => CurrentTarget is { IsHittable: true } || DynamicVars["TargetDebuffs"].PreviewValue >= 0;
    internal int PreviewHits(Creature? onlyEnemy) => 2 + ((CurrentTarget ?? onlyEnemy) is { } target
        ? ChartRules.DistinctDebuffs(target) : Math.Max(0, (int)DynamicVars["TargetDebuffs"].PreviewValue));

    protected override Task OnPlay(PlayerChoiceContext context, CardPlay play) =>
        Light ? Character.ChartRules.For(play.Player).Play(context, play) : PlayStandard(context, play);

    private Task PlayStandard(PlayerChoiceContext context, CardPlay play)
    {
        ArgumentNullException.ThrowIfNull(play.Target);
        // Snapshot the chosen target before any hit can change its debuffs.
        int extra = ChartRules.DistinctDebuffs(play.Target);
        return PippiCardAttacks.AttackTarget(context, this, play, Scaling, 2 + extra);
    }

    protected override void UpgradeStandard() => DynamicVars.Damage.UpgradeValueBy(4);
}
