using Pippi.PippiCode.Character;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using Pippi.PippiCode.Powers;

namespace Pippi.PippiCode.Relics;

public sealed class DrawingTablet : PippiRelic
{
    public override RelicRarity Rarity => RelicRarity.Ancient;

    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DynamicVar("Combo", 20), new DynamicVar("Bpm", 50)];

    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.FromPower<BpmPower>(), HoverTipFactory.FromPower<ComboPower>()];

    public override async Task AfterCardPlayed(PlayerChoiceContext context, CardPlay play)
    {
        if (play.Player != Owner || !LightMode.For(Owner) || Owner.Creature.IsDead) return;
        Flash();
        if (Owner.Creature.GetPower<ComboPower>() is { } combo)
            await combo.GainCombo(context, 5, play.Card);
        await PowerCmd.Apply<BpmPower>(context, Owner.Creature, 5, Owner.Creature, play.Card);
    }

    public override async Task BeforeHandDraw(Player player, PlayerChoiceContext choiceContext, ICombatState combatState)
    {
        if (player != Owner || player.Creature.IsDead || LightMode.For(Owner))
            return;

        Flash();
        var creature = player.Creature;
        if (creature.GetPower<ComboPower>() is { } combo)
            await combo.GainCombo(choiceContext, DynamicVars["Combo"].IntValue);

        int bpm = DynamicVars["Bpm"].IntValue;
        if (creature.GetPower<BpmPower>() is null)
            bpm += BpmPower.StartingBpm;
        await PowerCmd.Apply<BpmPower>(choiceContext, creature, bpm, creature, null);
    }

}
