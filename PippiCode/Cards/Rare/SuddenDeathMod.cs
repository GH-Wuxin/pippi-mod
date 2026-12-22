using Pippi.PippiCode.Character;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using Pippi.PippiCode.Powers;

namespace Pippi.PippiCode.Cards;

public sealed class SuddenDeathMod() : PippiModCard(2, CardType.Power, TargetType.Self)
{

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (Light) await PowerCmd.Apply<MegaCrit.Sts2.Core.Models.Powers.FrailPower>(choiceContext, Owner.Creature, DynamicVars["Frail"].IntValue, Owner.Creature, this);
        await PowerCmd.Apply<SuddenDeathModPower>(choiceContext, Owner.Creature, 1, Owner.Creature, this);
    }

    protected override void UpgradeStandard() => EnergyCost.UpgradeBy(-1);
}
