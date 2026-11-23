using Pippi.PippiCode.Character;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using Pippi.PippiCode.Powers;

namespace Pippi.PippiCode.Cards;

public sealed class SpunOutMod() : PippiModCard(1, CardType.Power, TargetType.Self)
{
    protected override Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay) =>
        PippiBalance.FirstResolution(cardPlay)
            ? PowerCmd.Apply<SpunOutModPower>(choiceContext, Owner.Creature, IsUpgraded ? 2 : 1, Owner.Creature, this)
            : Task.CompletedTask;
}
