using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;
using Pippi.PippiCode.Powers;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using Pippi.PippiCode.Character;

namespace Pippi.PippiCode.Cards;

public sealed class CampOvertime() : PippiCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    protected override IEnumerable<CardKeyword> StandardKeywords => [CardKeyword.Exhaust];

    protected override IEnumerable<DynamicVar> StandardVars =>
        [new CardsVar(3), new DynamicVar("Discount", 40)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (PippiFight.For(Owner.Creature) is { } fight)
        {
            int prior = fight.RestDiscount;
            fight.BankRestDiscount(DynamicVars["Discount"].IntValue);
            if (fight.RestDiscount > prior)
                PippiSkillDisplay.SaveCampCoupon(this);
        }
        await CardPileCmd.Draw(choiceContext, DynamicVars.Cards.IntValue, Owner);
    }

    protected override void UpgradeStandard()
    {
        DynamicVars["Discount"].UpgradeValueBy(20);
        DynamicVars.Cards.UpgradeValueBy(1);
    }
}
