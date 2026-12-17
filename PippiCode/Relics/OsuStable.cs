using Pippi.PippiCode.Character;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using Pippi.PippiCode.Powers;

namespace Pippi.PippiCode.Relics;

public sealed class OsuStable : PippiRelic
{
    public override RelicRarity Rarity => RelicRarity.Rare;
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        LightMode.Current ? [] : [HoverTipFactory.FromPower<BpmPower>()];

    public override Task AfterObtained() => Peppy.Fuse(this);

    public override Task BeforeHandDraw(Player player, PlayerChoiceContext context, ICombatState combatState)
    {
        if (player != Owner || player.Creature.IsDead || LightMode.For(player))
            return Task.CompletedTask;
        Flash();
        var creature = player.Creature;
        int gain = 15 + (creature.HasPower<BpmPower>() ? 0 : BpmPower.StartingBpm);
        return PowerCmd.Apply<BpmPower>(context, creature, gain, creature, null);
    }
}
