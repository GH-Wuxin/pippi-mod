using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using Pippi.PippiCode.Powers;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;

namespace Pippi.PippiCode.Cards;

public sealed class FingerSwitch() : PippiCard(2, CardType.Attack, CardRarity.Uncommon, TargetType.RandomEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DamageVar(10, ValueProp.Move)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await CreateAttack(cardPlay).TargetingRandomOpponents(CombatState!, allowDuplicates: true)
            .WithHitCount(2).OnlyPlayAnimOnce().Execute(choiceContext);
        if (CombatManager.Instance.IsOverOrEnding || Owner.Creature.IsDead ||
            !Owner.PlayerCombatState!.Hand.Cards.Any(PpReworkPower.CanReroll))
            return;

        var selection = await CardSelectCmd.FromHand(choiceContext, Owner, new CardSelectorPrefs(SelectionScreenPrompt, 1),
            PpReworkPower.CanReroll, this);
        if (selection.FirstOrDefault() is { } chosen)
            PpReworkPower.Reroll(chosen);
    }

    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(5);
}
