using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using Pippi.PippiCode.Character;

namespace Pippi.PippiCode.Cards;

public sealed class SightRead() : PippiCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    public override bool GainsBlock => true;
    protected override IEnumerable<DynamicVar> StandardVars =>
        [new GrowthBlockVar(14), new CardsVar(1)];

    protected override Task OnPlay(PlayerChoiceContext context, CardPlay play) =>
        Light ? ChartRules.For(play.Player).Play(context, play) : PlayStandard(context, play);

    private async Task PlayStandard(PlayerChoiceContext context, CardPlay play)
    {
        await PippiBalance.GainGrowthBlock(context, play, DynamicVars.Block.BaseValue);
        var options = PileType.Discard.GetPile(Owner).Cards.ToList();
        var ordered = new List<CardModel>();
        while (options.Count > 0 && ordered.Count < DynamicVars["Cards"].IntValue)
        {
            var chosen = (await CardSelectCmd.FromSimpleGrid(context, options.ToArray(), Owner,
                new CardSelectorPrefs(SelectionScreenPrompt, 0, 1))).FirstOrDefault();
            if (chosen == null || !options.Remove(chosen)) break;
            ordered.Add(chosen);
        }
        foreach (var next in ordered.AsEnumerable().Reverse())
            if (next.Owner == Owner && next.Pile?.Type == PileType.Discard)
                await CardPileCmd.Add(next, PileType.Draw, CardPilePosition.Top);
    }

    protected override void UpgradeStandard() => DynamicVars["Cards"].UpgradeValueBy(1);
}
