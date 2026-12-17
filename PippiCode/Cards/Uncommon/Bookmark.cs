using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;
using Pippi.PippiCode.Character;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using Pippi.PippiCode.Powers;

namespace Pippi.PippiCode.Cards;

public sealed class Bookmark() : PippiCard(3, CardType.Skill, CardRarity.Uncommon, TargetType.AnyEnemy)
{
    public override bool GainsBlock => !Light;
    protected override IEnumerable<CardKeyword> StandardKeywords => [CardKeyword.Exhaust];
    protected override IEnumerable<DynamicVar> StandardVars =>
        [new BlockVar(28, ValueProp.Move), new CardsVar(3), new DynamicVar("Percent", 50)];

    protected override Task OnPlay(PlayerChoiceContext context, CardPlay play) =>
        Light ? Character.ChartRules.For(play.Player).Play(context, play) : PlayStandard(context, play);

    private async Task PlayStandard(PlayerChoiceContext context, CardPlay play)
    {
        await CreatureCmd.GainBlock(Owner.Creature, DynamicVars.Block, play);
        await CardPileCmd.Draw(context, DynamicVars.Cards.BaseValue, Owner);
        if (play.Target is { IsHittable: true } target)
            await PowerCmd.Apply<BookmarkPower>(context, target, DynamicVars["Percent"].BaseValue, Owner.Creature, this);
    }

    protected override void UpgradeStandard() => EnergyCost.UpgradeBy(-1);
}
