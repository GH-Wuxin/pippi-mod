using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using Pippi.PippiCode.Powers;
using Pippi.PippiCode.Character;

namespace Pippi.PippiCode.Cards;

public sealed class NumberOne() : PippiCard(1, CardType.Power, CardRarity.Rare, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DynamicVar("Combo", 20), new DynamicVar("InitialCombo", 50)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (!PippiBalance.FirstResolution(cardPlay))
            return;
        await GainCombo(choiceContext, cardPlay, DynamicVars["InitialCombo"].IntValue);
        await PowerCmd.Apply<NumberOnePower>(choiceContext, Owner.Creature, DynamicVars["Combo"].BaseValue, Owner.Creature, this);
    }

    protected override void OnUpgrade()
    {
        DynamicVars["Combo"].UpgradeValueBy(10);
        DynamicVars["InitialCombo"].UpgradeValueBy(30);
    }
}
