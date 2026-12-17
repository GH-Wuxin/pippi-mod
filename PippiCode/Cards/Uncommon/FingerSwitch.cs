using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using Pippi.PippiCode.Character;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using Pippi.PippiCode.Powers;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;

namespace Pippi.PippiCode.Cards;

public sealed class FingerSwitch() : PippiCard(1, CardType.Attack, CardRarity.Uncommon, TargetType.RandomEnemy)
{
    private static bool CanReroll(CardModel card) => card.EnergyCost.Canonical >= 0 && !card.Keywords.Contains(CardKeyword.Unplayable);

    protected override IEnumerable<DynamicVar> StandardVars =>
        [new DamageVar(8, ValueProp.Move), new DynamicVar("Hits", 3)];

    protected override Task OnPlay(PlayerChoiceContext context, CardPlay play) =>
        Light ? Character.ChartRules.For(play.Player).Play(context, play) : PlayStandard(context, play);

    private async Task PlayStandard(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await CreateAttack(cardPlay).TargetingRandomOpponents(CombatState!, allowDuplicates: true)
            .WithHitCount(DynamicVars["Hits"].IntValue).OnlyPlayAnimOnce().ExecutePresented(choiceContext, this);
        if (CombatManager.Instance.IsOverOrEnding || Owner.Creature.IsDead ||
            !Owner.PlayerCombatState!.Hand.Cards.Any(CanReroll))
            return;
        var selection = await CardSelectCmd.FromHand(choiceContext, Owner,
            new CardSelectorPrefs(SelectionScreenPrompt, 1), CanReroll, this);
        if (selection.FirstOrDefault() is { } chosen)
        {
            PippiBalance.GrantNextPlayCost(chosen, Owner.RunState.Rng.CombatEnergyCosts.NextInt(4));
            PippiAttackAccents.ShowCostTurn(chosen);
        }
    }

    protected override void UpgradeStandard()
    {
        DynamicVars.Damage.UpgradeValueBy(4);
    }
}
