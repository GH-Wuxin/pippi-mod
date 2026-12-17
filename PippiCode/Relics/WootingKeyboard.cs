using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Models;
using Pippi.PippiCode.Character;
using Pippi.PippiCode.Powers;

namespace Pippi.PippiCode.Relics;

public sealed class WootingKeyboard : PippiRelic
{
    public override RelicRarity Rarity => RelicRarity.Rare;

    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromPower<BpmPower>()];

    public override Task AfterPowerAmountChanged(PlayerChoiceContext context, PowerModel power, decimal amount,
        Creature? applier, CardModel? cardSource)
    {
        const int threshold = 260;
        if (power is not BpmPower || power.Owner != Owner.Creature || !LightMode.For(Owner) || IsMelted ||
            Owner.Creature.IsDead || amount <= 0 || power.Amount < threshold || power.Amount - amount >= threshold)
            return Task.CompletedTask;

        Flash();
        return PlayerCmd.GainEnergy(1, Owner);
    }

    public override async Task BeforeHandDraw(Player player, PlayerChoiceContext choiceContext, ICombatState combatState)
    {
        if (player != Owner || player.Creature.IsDead || LightMode.For(player))
            return;
        Flash();
        var creature = player.Creature;
        int bpm = creature.HasPower<BpmPower>() ? 10 : BpmPower.StartingBpm + 10;
        await PowerCmd.Apply<BpmPower>(choiceContext, creature, bpm, creature, null);
    }
}
