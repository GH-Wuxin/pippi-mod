using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Potions;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using Pippi.PippiCode.Powers;
using Pippi.PippiCode.Character;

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
        bool light=LightMode.For(Owner);
        int bpm=light ? DynamicVars["Bpm"].IntValue : Math.Max(DynamicVars["Bpm"].IntValue, 727-self.GetPowerAmount<BpmPower>());
        await PowerCmd.Apply<BpmPower>(context, self, bpm, self, null);
        if (self.GetPower<ComboPower>() is { } combo)
            await combo.GainCombo(context, light ? DynamicVars["Combo"].IntValue : Math.Max(DynamicVars["Combo"].IntValue, 727-combo.DisplayAmount));
    }
}
