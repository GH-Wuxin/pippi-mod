using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;
using Pippi.PippiCode.Character;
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
        if (!PippiBalance.FirstResolution(cardPlay))
            return;
        var candidates = PileType.Exhaust.GetPile(Owner).Cards
            .Where(card => card is not EzPower && (card.Type == CardType.Attack ||
                (card.Type == CardType.Skill && card.GainsBlock))).ToArray();
        if (candidates.Length == 0)
            return;
        var selected = (await CardSelectCmd.FromSimpleGrid(choiceContext, candidates, Owner,
            new CardSelectorPrefs(SelectionScreenPrompt, 1))).FirstOrDefault();
        if (selected is null)
            return;
        var moved = await CardPileCmd.Add(selected, PileType.Hand);
        if (!moved.success)
            return;
        if (IsUpgraded)
            PippiBalance.GrantNextPlayDiscount(moved.cardAdded, 1);
        // A card exhausted from hand before being played must not accumulate recovery contracts.
        foreach (var previous in Owner.Creature.Powers.OfType<RecoveredAttackPower>()
            .Where(power => power.Card == moved.cardAdded).ToArray())
            await PowerCmd.Remove(previous);
        if (await PowerCmd.Apply<RecoveredAttackPower>(choiceContext, Owner.Creature,
            DynamicVars["Pp"].IntValue, Owner.Creature, this) is { } recovery)
            recovery.Card = moved.cardAdded;
    }

    protected override void OnUpgrade() => DynamicVars["Pp"].UpgradeValueBy(10);
}
