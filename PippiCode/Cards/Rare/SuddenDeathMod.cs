using Pippi.PippiCode.Character;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using Pippi.PippiCode.Powers;

namespace Pippi.PippiCode.Cards;

public sealed class SuddenDeathMod() : PippiModCard(1, CardType.Power, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> StandardVars => [new DynamicVar("Combo", 150)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (Light) await PowerCmd.Apply<MegaCrit.Sts2.Core.Models.Powers.FrailPower>(choiceContext, Owner.Creature, DynamicVars["Frail"].IntValue, Owner.Creature, this);
        await GainCombo(choiceContext, cardPlay, DynamicVars["Combo"].IntValue);
        await PowerCmd.Apply<SuddenDeathModPower>(choiceContext, Owner.Creature, 1, Owner.Creature, this);
    }

    protected override void UpgradeStandard() => DynamicVars["Combo"].UpgradeValueBy(50);
}
