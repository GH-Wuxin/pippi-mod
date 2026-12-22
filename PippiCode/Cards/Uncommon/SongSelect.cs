using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using Pippi.PippiCode.Character;

namespace Pippi.PippiCode.Cards;

public sealed class SongSelect() : PippiCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    protected override IEnumerable<CardKeyword> StandardKeywords => [CardKeyword.Exhaust];
    protected override IEnumerable<DynamicVar> StandardVars =>
        [new CardsVar(2)];

    protected override Task OnPlay(PlayerChoiceContext context, CardPlay play) =>
        Light ? ChartRules.For(play.Player).Play(context, play) : PlayStandard(context, play);

    private async Task PlayStandard(PlayerChoiceContext context, CardPlay play)
    {
        var rules = ChartRules.For(Owner);
        var first = await rules.TakeIntoHand(context, this, PileType.Draw, c => c is BeatmapCard);
        if (first == null) return;
        if (IsUpgraded) first.GiveSingleTurnRetain();
        var second = await rules.TakeIntoHand(context, this, PileType.Draw, c => c is BeatmapCard && c.Id != first.Id);
        if (IsUpgraded) second?.GiveSingleTurnRetain();
    }
}
