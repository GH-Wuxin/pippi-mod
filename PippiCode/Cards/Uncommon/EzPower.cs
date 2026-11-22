using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using Pippi.PippiCode.Powers;

namespace Pippi.PippiCode.Cards;

public sealed class EzPower() : PippiCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DynamicVar("Pp", 15)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var attack = (await CardSelectCmd.FromCombatPile(choiceContext, PileType.Exhaust.GetPile(Owner), Owner,
            new CardSelectorPrefs(SelectionScreenPrompt, 1), card => card.Type == CardType.Attack)).FirstOrDefault();
        if (attack is null)
            return;
        var moved = await CardPileCmd.Add(attack, PileType.Hand);
        if (moved.success && await PowerCmd.Apply<RecoveredAttackPower>(choiceContext, Owner.Creature, DynamicVars["Pp"].IntValue, Owner.Creature, this) is { } recovery)
            recovery.Card = moved.cardAdded;
    }

    protected override void OnUpgrade() => DynamicVars["Pp"].UpgradeValueBy(10);
}
