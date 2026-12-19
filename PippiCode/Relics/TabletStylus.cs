using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using Pippi.PippiCode.Character;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.HoverTips;
using Pippi.PippiCode.Powers;

namespace Pippi.PippiCode.Relics;

public sealed class TabletStylus : PippiRelic
{
    public override RelicRarity Rarity => RelicRarity.Uncommon;

    private int _best;

    public override Task BeforeCombatStart()
    {
        _best = 0;
        return Task.CompletedTask;
    }

    public override async Task AfterPowerAmountChanged(PlayerChoiceContext context, PowerModel power,
        decimal amount, Creature? applier, CardModel? cardSource)
    {
        if (power is not BpmPower || power.Owner != Owner.Creature || IsMelted || LightMode.For(Owner)) return;
        int tier = PippiBalanceRules.AvailableEnergy(power.Amount);
        if (tier <= _best) return;
        int gained = tier - _best;
        _best = tier;
        Flash();
        await PowerCmd.Apply<StrengthPower>(context, Owner.Creature, gained, Owner.Creature, cardSource);
        await PowerCmd.Apply<DexterityPower>(context, Owner.Creature, gained, Owner.Creature, cardSource);
    }
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromPower<BpmPower>()];
}
