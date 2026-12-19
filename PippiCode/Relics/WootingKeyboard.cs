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
        if (power is not BpmPower || power.Owner != Owner.Creature || IsMelted ||
            Owner.Creature.IsDead || amount <= 0) return Task.CompletedTask;
        int before = Math.Max(0, power.Amount - (int)amount);
        int crossed = LightMode.For(Owner)
            ? (before < 260 && power.Amount >= 260 ? 1 : 0)
            : power.Amount / 100 - Math.Max(BpmPower.StartingBpm, before) / 100;
        if (crossed <= 0) return Task.CompletedTask;
        Flash();
        return PlayerCmd.GainEnergy(crossed, Owner);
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
