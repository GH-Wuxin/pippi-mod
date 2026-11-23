using Pippi.PippiCode.Character;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;

namespace Pippi.PippiCode.Cards;

public sealed class FlashlightMod() : PippiModCard(3, CardType.Attack, TargetType.AllEnemies)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DamageVar(8, ValueProp.Move), new DynamicVar("Hits", 8), new DynamicVar("Threshold", 300)];

    protected override bool IsPlayable => CurrentCombo >= DynamicVars["Threshold"].IntValue;

    public override bool ShouldPlay(CardModel card, AutoPlayType autoPlayType) => card != this || IsPlayable;

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var state = CombatState!;
        if (Character.PippiFight.For(Owner.Creature) is { } fight)
            fight.SilverGrade = true;
        await CreateAttack(cardPlay).TargetingAllOpponents(state).WithHitCount(DynamicVars["Hits"].IntValue)
            .OnlyPlayAnimOnce().Execute(choiceContext);
        if (!PippiBalance.FirstResolution(cardPlay))
            return;
        foreach (var enemy in state.HittableEnemies.ToArray())
            await CreatureCmd.Stun(enemy);
    }

    protected override void OnUpgrade()
    {
        DynamicVars["Hits"].UpgradeValueBy(2);
        DynamicVars["Threshold"].UpgradeValueBy(-100);
    }
}
