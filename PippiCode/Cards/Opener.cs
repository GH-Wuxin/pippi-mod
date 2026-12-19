using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using Pippi.PippiCode.Character;

namespace Pippi.PippiCode.Cards;

public sealed class Opener() : PippiCard(0, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy)
{
    protected override IEnumerable<CardKeyword> StandardKeywords => [CardKeyword.Exhaust];
    protected override IEnumerable<DynamicVar> StandardVars =>
        [new PeakDamageVar(7, 3)];

    protected override Task OnPlay(PlayerChoiceContext context, CardPlay play) =>
        Light ? Character.ChartRules.For(play.Player).Play(context, play) : PlayStandard(context, play);

    private async Task PlayStandard(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await PippiCardAttacks.AttackTarget(choiceContext, this, cardPlay, 3, phase: 1);
        if (CombatManager.Instance.IsOverOrEnding) return;
        var song = PileType.Draw.GetPile(Owner).Cards.OfType<BeatmapCard>().FirstOrDefault();
        await ChartRules.Auto(choiceContext, cardPlay, song);
    }

    protected override void UpgradeStandard() => DynamicVars.Damage.UpgradeValueBy(3);
}
