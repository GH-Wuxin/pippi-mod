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
        Light ? [HoverTipFactory.FromPower<BpmPower>()] : [HoverTipFactory.FromPower<VulnerablePower>(), HoverTipFactory.FromPower<BpmPower>()];

    protected override Task OnPlay(PlayerChoiceContext context, CardPlay play) =>
        Light ? Character.ChartRules.For(play.Player).Play(context, play) : PlayStandard(context, play);

    private async Task PlayStandard(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        ArgumentNullException.ThrowIfNull(cardPlay.Target);
        var target = cardPlay.Target;
        int bpm = CurrentBpm;
        bool highBpm = bpm >= 200;
        int vulnerable = DynamicVars["Vulnerable"].IntValue;
        if (!Light)
        {
            await PippiAttackAccents.ApplyVulnerable(choiceContext, target, vulnerable + (highBpm ? 1 : 0), Owner.Creature, this);
            await PippiCardAttacks.AttackTarget(choiceContext, this, cardPlay, 10, phase: highBpm ? 1 : 0);
            return;
        }

        await PippiCardAttacks.AttackTarget(choiceContext, this, cardPlay, 10, phase: highBpm ? 1 : 0);
        if (!target.IsAlive) return;
        await PippiAttackAccents.ApplyVulnerable(choiceContext, target, vulnerable, Owner.Creature, this);
        if (bpm > 200)
            await PowerCmd.Apply<WeakPower>(choiceContext, target, 1, Owner.Creature, this);
    }

    protected override void UpgradeStandard()
    {
        DynamicVars.Damage.UpgradeValueBy(10);
        DynamicVars["Vulnerable"].UpgradeValueBy(1);
    }
}
