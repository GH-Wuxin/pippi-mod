using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using Pippi.PippiCode.Character;

namespace Pippi.PippiCode.Cards;

public sealed class SliderTick() : PippiCard(1, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy)
{
    protected override bool IsPlayable => !Light || CombatState is null || CurrentCombo >= 150;
    public override bool ShouldPlay(CardModel card, AutoPlayType mode) => card != this || IsPlayable;
    protected override IEnumerable<DynamicVar> StandardVars =>
        [new DamageVar(6, MegaCrit.Sts2.Core.ValueProps.ValueProp.Move)];

    protected override Task OnPlay(PlayerChoiceContext context, CardPlay play) =>
        Light ? ChartRules.For(play.Player).Play(context, play) : PlayStandard(context, play);

    private async Task PlayStandard(PlayerChoiceContext context, CardPlay play)
    {
        await AttackTarget(context, play);
        if (PileType.Draw.GetPile(Owner).Cards.FirstOrDefault() is { Type: CardType.Attack } top)
            await ChartRules.Auto(context, play, top);
    }

    protected override void UpgradeStandard() => DynamicVars.Damage.UpgradeValueBy(4);
}
