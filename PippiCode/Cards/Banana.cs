using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;

namespace Pippi.PippiCode.Cards;

public sealed class Banana() : PippiCard(-1, CardType.Status, CardRarity.Status, TargetType.None)
{
    public override bool CanBeGeneratedInCombat => false;
    public override bool CanBeGeneratedByModifiers => false;
    protected override IEnumerable<CardKeyword> StandardKeywords => [CardKeyword.Unplayable];
    protected override Task OnPlay(PlayerChoiceContext context, CardPlay play) => Task.CompletedTask;
    protected override void UpgradeStandard() { }
}
