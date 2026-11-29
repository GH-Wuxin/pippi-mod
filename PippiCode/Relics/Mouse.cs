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

    public override async Task BeforeCombatStart()
    {
        var creature = Owner.Creature;
        if (creature.IsDead)
            return;
        var context = new ThrowingPlayerChoiceContext();
        var combo = creature.GetPower<ComboPower>() ?? await PowerCmd.Apply<ComboPower>(context, creature, 1, creature, null);
        if (combo is null)
            return;
        Flash();
        await combo.GainCombo(context, LightMode.For(Owner) ? 25 : 20);
    }
}
