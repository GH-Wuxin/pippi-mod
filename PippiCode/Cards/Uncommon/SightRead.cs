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
    protected override IEnumerable<DynamicVar> StandardVars => [new GrowthBlockVar(14)];

    protected override Task OnPlay(PlayerChoiceContext context, CardPlay play) =>
        Light ? Character.ChartRules.For(play.Player).Play(context, play) : PlayStandard(context, play);

    private async Task PlayStandard(PlayerChoiceContext context, CardPlay play)
    {
        await PippiBalance.GainGrowthBlock(context, play, DynamicVars.Block.BaseValue);
        if (!PippiBalance.IsManual(play)) return;

        var options = PileType.Discard.GetPile(Owner).Cards.ToArray();
        if (options.Length == 0) return;
        var chosen = (await CardSelectCmd.FromSimpleGrid(context, options, Owner,
            new CardSelectorPrefs(SelectionScreenPrompt, 0, 1))).FirstOrDefault();
        if (chosen?.Pile?.Type != PileType.Discard || chosen.Owner != Owner) return;

        var moved = await CardPileCmd.Add(chosen, PileType.Draw, CardPilePosition.Top);
        if (moved.success && moved.cardAdded.Pile?.Type == PileType.Draw)
            PippiSkillDisplay.Confirm(this);
    }

    protected override void UpgradeStandard() => DynamicVars.Block.UpgradeValueBy(5);
}
