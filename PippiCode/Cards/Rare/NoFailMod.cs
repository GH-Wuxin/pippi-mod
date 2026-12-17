using Pippi.PippiCode.Character;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using Pippi.PippiCode.Powers;

namespace Pippi.PippiCode.Cards;

public sealed class NoFailMod() : PippiModCard(1, CardType.Skill, TargetType.Self)
{
    protected override IEnumerable<CardKeyword> StandardKeywords =>
        Light ? [CardKeyword.Retain] : [CardKeyword.Retain, Delete];
    protected override IEnumerable<DynamicVar> StandardVars => [new CardsVar(2)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await PowerCmd.Apply<NoFailModPower>(choiceContext, Owner.Creature, Light ? DynamicVars["Turns"].IntValue : 1, Owner.Creature, this);
        if (!Light) await CardPileCmd.Draw(choiceContext, DynamicVars.Cards.BaseValue, Owner);
    }

    protected override void UpgradeStandard() => EnergyCost.UpgradeBy(-1);
}
