using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using Pippi.PippiCode.Character;
using MegaCrit.Sts2.Core.Localization.DynamicVars;

namespace Pippi.PippiCode.Powers;

public sealed class BookmarkPower : InstancedPippiPower
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DynamicVar("RecordedCombo", 0), new DynamicVar("ComboCap", 200)];
    internal int RecordedCombo
    {
        get => DynamicVars["RecordedCombo"].IntValue;
        set => DynamicVars["RecordedCombo"].BaseValue = value;
    }
    internal int ComboCap
    {
        get => DynamicVars["ComboCap"].IntValue;
        set => DynamicVars["ComboCap"].BaseValue = value;
    }
    internal int SpentAtRecording { get; set; }

    public override async Task BeforeHandDraw(Player player, PlayerChoiceContext choiceContext, ICombatState combatState)
    {
        if (player != Owner.Player)
            return;
        int missing = Amount - Owner.GetPowerAmount<BpmPower>();
        if (missing > 0)
            await PowerCmd.Apply<BpmPower>(choiceContext, Owner, missing, Owner, null);
        if (PippiFight.For(Owner) is { } fight && Owner.GetPower<ComboPower>() is { } combo)
        {
            // Active payments are never refunded. Only rebuild below the adjusted snapshot.
            int target = Math.Max(0, RecordedCombo - Math.Max(0, fight.ComboSpent - SpentAtRecording));
            int rebuild = Math.Min(ComboCap, target - fight.Combo);
            if (rebuild > 0)
                await combo.GainCombo(choiceContext, rebuild, null);
        }
        await PowerCmd.Remove(this);
    }
}
