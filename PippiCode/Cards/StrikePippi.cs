using MegaCrit.Sts2.Core.CardSelection;
using Pippi.PippiCode.Ancients;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using Pippi.PippiCode.Character;
using Pippi.PippiCode.Powers;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;

namespace Pippi.PippiCode.Cards;

public sealed class StrikePippi() : PippiCard(1, CardType.Attack, CardRarity.Basic, TargetType.AnyEnemy)
{
    protected override HashSet<CardTag> CanonicalTags => [CardTag.Strike];
    protected override IEnumerable<DynamicVar> StandardVars => [new PeakDamageVar(6, 2)];

    internal bool RiceActive => IsMutable && Light && LightHandLimit.Enabled(Owner) && Owner.GetRelic<Rice>() is { IsMelted: false };
    internal decimal RiceHit => DynamicVars.Damage.BaseValue - (IsUpgraded ? 3 : 2);

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (RiceActive && cardPlay.Target is { } target)
        {
            await DamageCmd.Attack(RiceHit).FromCard(this,cardPlay).WithPippiHitEffect()
                .Targeting(target).WithHitCount(2).ExecutePresented(choiceContext, this, target: target);
            return;
        }
        await PippiCardAttacks.AttackTarget(choiceContext, this, cardPlay, 2);
    }

    protected override void UpgradeStandard() => DynamicVars.Damage.UpgradeValueBy(3);
}
