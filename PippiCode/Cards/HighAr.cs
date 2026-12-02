using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models;
using Pippi.PippiCode.Character;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models.Powers;
using Pippi.PippiCode.Powers;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;

namespace Pippi.PippiCode.Cards;

public sealed class HighAr() : PippiCard(2, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> StandardVars =>
        [new PeakDamageVar(28, 10), new DynamicVar("Vulnerable", 1)];
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.FromPower<VulnerablePower>(), HoverTipFactory.FromPower<BpmPower>()];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        ArgumentNullException.ThrowIfNull(cardPlay.Target);
        bool highBpm = CurrentBpm >= 200;
        int vulnerable = Light ? (highBpm ? DynamicVars["Vulnerable"].IntValue : 0)
            : DynamicVars["Vulnerable"].IntValue + (highBpm ? 1 : 0);
        if (vulnerable > 0)
            await PippiAttackAccents.ApplyVulnerable(choiceContext, cardPlay.Target, vulnerable, Owner.Creature, this);
        await PippiCardAttacks.AttackTarget(choiceContext, this, cardPlay, 10, phase: highBpm ? 1 : 0);
    }

    protected override void UpgradeStandard()
    {
        DynamicVars.Damage.UpgradeValueBy(10);
        DynamicVars["Vulnerable"].UpgradeValueBy(1);
    }
}
