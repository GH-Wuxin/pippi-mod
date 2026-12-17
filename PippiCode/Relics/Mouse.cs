using Pippi.PippiCode.Character;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using Pippi.PippiCode.Powers;

namespace Pippi.PippiCode.Relics;

public sealed class Mouse : PippiRelic
{
    public override RelicRarity Rarity => RelicRarity.Common;

    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromPower<ComboPower>()];

    private int _hits;
    public override bool ShowCounter => IsMutable && _hits > 0;
    public override int DisplayAmount => _hits;

    internal int CountHits(int hits)
    {
        int rewards = Math.DivRem(_hits + hits, 4, out _hits);
        InvokeDisplayAmountChanged();
        if (rewards > 0) Flash();
        return rewards * 20;
    }

    public override Task AfterCombatEnd(MegaCrit.Sts2.Core.Rooms.CombatRoom room)
    {
        _hits = 0;
        InvokeDisplayAmountChanged();
        return Task.CompletedTask;
    }

    public override async Task BeforeCombatStart()
    {
        _hits = 0;
        if (LightMode.For(Owner)) return;
        var creature = Owner.Creature;
        if (creature.IsDead)
            return;
        var context = new ThrowingPlayerChoiceContext();
        var combo = creature.GetPower<ComboPower>() ?? await PowerCmd.Apply<ComboPower>(context, creature, 1, creature, null);
        if (combo is null)
            return;
        Flash();
        await combo.GainCombo(context, 20);
    }
}
