using Pippi.PippiCode.Character;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using Pippi.PippiCode.Powers;

namespace Pippi.PippiCode.Relics;

public sealed class OneNote : PippiRelic
{
    public override RelicRarity Rarity => RelicRarity.Starter;
    public override RelicModel GetUpgradeReplacement() => ModelDb.Relic<DrawingTablet>().ToMutable();
    public override string PackedIconPath => $"{MainFile.ResPath}/images/ui/one_note.tres";
    protected override string PackedIconOutlinePath => PackedIconPath;
    protected override string BigIconPath => PackedIconPath;
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("Bpm", 30), new DynamicVar("Combo", 30)];
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.FromPower<BpmPower>(), HoverTipFactory.FromPower<ComboPower>()];

    public override async Task BeforeCombatStart()
    {
        var creature = Owner.Creature;
        if (creature.IsDead)
            return;

        int bpm = LightMode.For(Owner) ? 20 : DynamicVars["Bpm"].IntValue;
        if (creature.GetPower<BpmPower>() is null)
            bpm += BpmPower.StartingBpm;

        Flash();
        var context = new ThrowingPlayerChoiceContext();
        await PowerCmd.Apply<BpmPower>(context, creature, bpm, creature, null);
        var combo = creature.GetPower<ComboPower>() ?? await PowerCmd.Apply<ComboPower>(context, creature, 1, creature, null);
        if (combo is not null)
            await combo.GainCombo(context, LightMode.For(Owner) ? 20 : DynamicVars["Combo"].IntValue);
    }
}
