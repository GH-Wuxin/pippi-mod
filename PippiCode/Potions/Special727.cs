using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Potions;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using Pippi.PippiCode.Powers;

namespace Pippi.PippiCode.Potions;

public sealed class Special727 : PippiPotion
{
    public override PotionRarity Rarity => PotionRarity.Common;
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DynamicVar("Bpm", 120), new DynamicVar("Combo", 200)];
    public override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.FromPower<BpmPower>(), HoverTipFactory.FromPower<ComboPower>()];

    protected override async Task Drink(PlayerChoiceContext context, ICombatState combat)
    {
        // Use the combat meters' normal grant paths, including caps and milestone hooks.
        var self = Owner.Creature;
        await PowerCmd.Apply<BpmPower>(context, self, DynamicVars["Bpm"].IntValue, self, null);
        if (self.GetPower<ComboPower>() is { } combo)
            await combo.GainCombo(context, DynamicVars["Combo"].IntValue);
    }
}
