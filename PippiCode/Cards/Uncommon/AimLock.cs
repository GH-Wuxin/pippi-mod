using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models;
using Pippi.PippiCode.Character;
using Pippi.PippiCode.Powers;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;

namespace Pippi.PippiCode.Cards;

public sealed class AimLock() : PippiCard(2, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy)
{
    public override CardType Type => Light ? CardType.Skill : base.Type;
    public override TargetType TargetType => Light ? TargetType.Self : base.TargetType;
    protected override bool IsPlayable => !Light || CombatState is null || CurrentCombo > 0;
    public override bool ShouldPlay(CardModel card, AutoPlayType mode) => card != this || IsPlayable;
    protected override IEnumerable<DynamicVar> StandardVars => [new PeakDamageVar(18, 8)];
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.FromPower<ArtifactPower>()];

    protected override Task OnPlay(PlayerChoiceContext context, CardPlay play) =>
        Light ? Character.ChartRules.For(play.Player).Play(context, play) : PlayStandard(context, play);

    private async Task PlayStandard(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await PippiCardAttacks.AttackTarget(choiceContext, this, cardPlay, 8);
        await PippiArtifactDisplay.Gain(choiceContext, Owner.Creature, this);
    }

    protected override void UpgradeStandard() => EnergyCost.UpgradeBy(-1);
}
