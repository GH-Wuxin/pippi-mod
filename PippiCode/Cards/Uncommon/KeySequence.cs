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

public sealed class KeySequence() : PippiCard(1, CardType.Power, CardRarity.Uncommon, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> StandardVars => [new CardsVar(2), new EnergyVar(1)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        var owner = Owner.Creature;
        var power = (Light ? null : owner.GetPower<KeySequencePower>()) ??
            await PowerCmd.Apply<KeySequencePower>(context, owner, 1, owner, this);
        power?.UpgradeDraw(Light ? (IsUpgraded ? 2 : 1) : DynamicVars.Cards.IntValue);
    }

    protected override void UpgradeStandard() => DynamicVars.Cards.UpgradeValueBy(1);
}
