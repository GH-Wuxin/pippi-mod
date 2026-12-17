using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;
using Pippi.PippiCode.Character;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using Pippi.PippiCode.Powers;

namespace Pippi.PippiCode.Cards;

public sealed class ComboBreak() : PippiCard(1, CardType.Power, CardRarity.Uncommon, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> StandardVars =>
        [new CardsVar(5), new DynamicVar("Combo", 150), new EnergyVar(2)];

    protected override Task OnPlay(PlayerChoiceContext context, CardPlay play) =>
        Light ? Character.ChartRules.For(play.Player).Play(context, play) : PlayStandard(context, play);

    private async Task PlayStandard(PlayerChoiceContext context, CardPlay play)
    {
        var power = (ComboBreakPower)ModelDb.Power<ComboBreakPower>().ToMutable();
        power.Cards = DynamicVars.Cards.IntValue;
        power.Energy = DynamicVars.Energy.IntValue;
        await PowerCmd.Apply(context, power, Owner.Creature, DynamicVars["Combo"].BaseValue, Owner.Creature, this);
    }

    protected override void UpgradeStandard() => DynamicVars["Combo"].UpgradeValueBy(50);
}
