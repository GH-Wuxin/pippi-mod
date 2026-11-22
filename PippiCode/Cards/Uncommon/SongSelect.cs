using Pippi.PippiCode.Powers;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;

namespace Pippi.PippiCode.Cards;

public sealed class SongSelect() : PippiCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromPower<BpmPower>()];

    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DynamicVar("Look", 3)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var drawPile = PileType.Draw.GetPile(Owner);
        var top = drawPile.Cards.Take(DynamicVars["Look"].IntValue).ToArray();
        if (top.Length == 0)
            return;
        var pick = (await CardSelectCmd.FromSimpleGrid(choiceContext, top, Owner,
            new CardSelectorPrefs(SelectionScreenPrompt, 1))).FirstOrDefault();
        if (pick is null)
            return;
        await CardPileCmd.Add(pick, PileType.Hand);
        var rest = top.Where(card => card != pick && card.Pile == drawPile).ToArray();
        if (rest.Length > 0)
        {
            await CardCmd.Discard(choiceContext, rest);
            await GainBpm(choiceContext, 10 * rest.Length);
        }
    }

    protected override void OnUpgrade() => DynamicVars["Look"].UpgradeValueBy(1);
}
