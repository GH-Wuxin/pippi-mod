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
    protected override IEnumerable<CardKeyword> StandardKeywords => [Delete];

    protected override Task OnPlay(PlayerChoiceContext context, CardPlay play) =>
        Light ? Character.ChartRules.For(play.Player).Play(context, play) : PlayStandard(context, play);

    private async Task PlayStandard(PlayerChoiceContext context, CardPlay play)
    {
        var used = Light ? PippiBalance.For(Owner)?.RecoveredFromExhaust : null;
        var candidates = CardPile.GetCards(Owner, PileType.Draw, PileType.Discard, PileType.Exhaust)
            .Where(c => c.Pile?.Type != PileType.Exhaust || used?.Contains(c) != true).ToArray();
        if (candidates.Length == 0)
            return;
        var selected = (await CardSelectCmd.FromSimpleGrid(context, candidates, Owner,
            new CardSelectorPrefs(SelectionScreenPrompt, 1))).FirstOrDefault();
        if (selected is null) return;
        bool fromExhaust = selected.Pile?.Type == PileType.Exhaust;
        var moved = await CardPileCmd.Add(selected, PileType.Hand);
        if (fromExhaust && moved.success && moved.cardAdded.Pile?.Type == PileType.Hand) used?.Add(selected);
    }

    protected override void UpgradeStandard() => EnergyCost.UpgradeBy(-1);
}
