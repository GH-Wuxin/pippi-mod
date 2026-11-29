using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using Pippi.PippiCode.Powers;
using Pippi.PippiCode.Character;

namespace Pippi.PippiCode.Cards;

public sealed class PpRework() : PippiCard(3, CardType.Power, CardRarity.Rare, TargetType.Self)
{
    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        var power = Owner.Creature.GetPower<PpReworkPower>() ??
            await PowerCmd.Apply<PpReworkPower>(context, Owner.Creature, 1, Owner.Creature, this);
        if (Light && power is not null) power.LightPicks = Math.Max(power.LightPicks, DynamicVars["Picks"].IntValue);
        else if (IsUpgraded && power is not null)
            await power.ChooseFixedCosts(context);
    }
}
