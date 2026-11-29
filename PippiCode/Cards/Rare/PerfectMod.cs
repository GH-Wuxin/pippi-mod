using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using Pippi.PippiCode.Character;
using Pippi.PippiCode.Powers;
using MegaCrit.Sts2.Core.Models.Powers;

namespace Pippi.PippiCode.Cards;

public sealed class PerfectMod() : PippiModCard(3, CardType.Power, TargetType.Self)
{
    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        if (!PippiEconomyClaims.TryClaim(this, "Perfect") || PippiFight.For(Owner.Creature) is not { } fight)
            return;
        fight.EnablePerfectReward(this);
        await PowerCmd.Apply<PerfectModPower>(context, Owner.Creature, 1, Owner.Creature, this);
    }

    protected override void UpgradeStandard() => EnergyCost.UpgradeBy(-1);
}
