using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using Pippi.PippiCode.Character;
using MegaCrit.Sts2.Core.HoverTips;
using Pippi.PippiCode.Powers;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;

namespace Pippi.PippiCode.Cards;

public sealed class Jump() : PippiCard(1, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy)
{
    internal const int LightComboCost = 15;
    protected override bool IsPlayable => CombatState is null || !Light || CurrentCombo >= LightComboCost;
    public override bool ShouldPlay(CardModel card, AutoPlayType autoPlayType) => card != this || IsPlayable;

    protected override IEnumerable<DynamicVar> StandardVars =>
        [new PeakDamageVar(18, 6), new DynamicVar("Combo", 30)];
    protected override IEnumerable<IHoverTip> ExtraHoverTips => Light
        ? [HoverTipFactory.FromPower<ComboPower>(), HoverTipFactory.FromPower<VulnerablePower>()]
        : [HoverTipFactory.FromPower<ComboPower>()];

    protected override Task OnPlay(PlayerChoiceContext context, CardPlay play) =>
        Light ? Character.ChartRules.For(play.Player).Play(context, play) : PlayStandard(context, play);

    private async Task PlayStandard(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await PippiCardAttacks.AttackTarget(choiceContext, this, cardPlay, 6);
        if (Light && cardPlay.Target is { IsAlive: true } target)
            await PippiAttackAccents.ApplyVulnerable(choiceContext, target, DynamicVars["Vulnerable"].IntValue, Owner.Creature, this);
        await GainCombo(choiceContext, cardPlay, DynamicVars["Combo"].IntValue);
    }

    protected override void UpgradeStandard()
    {
        DynamicVars.Damage.UpgradeValueBy(6);
        DynamicVars["Combo"].UpgradeValueBy(20);
    }
}
