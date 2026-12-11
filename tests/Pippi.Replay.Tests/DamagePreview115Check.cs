using HarmonyLib;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.ValueProps;
using Pippi.PippiCode.Powers;

public static partial class ReplayCheck
{
    private sealed partial class CombatCheck
    {
        internal async Task VerifyDamagePreview115(bool light)
        {
            const ValueProp props = ValueProp.Unblockable | ValueProp.Unpowered;
            await CreatureCmd.SetCurrentHp(Owner, 5);
            var noFail = await PowerCmd.Apply<NoFailModPower>(_context, Owner, 1, Owner, null, silent:true)
                ?? throw new InvalidOperationException("No Fail power was not applied.");
            var lim = AccessTools.Field(typeof(NoFailModPower), "_limitedNextHit");
            Check("Immediate preview preserves 1 HP", (int)noFail.ModifyHpLostAfterOstyLate(Owner, 9, props, Enemy, null, DamagePreviewTiming.Immediate), 4);
            Check("Preview did not arm the rescue cue", (bool)lim.GetValue(noFail)! ? 1 : 0, 0);
            Check("Future poison ignores expiring No Fail", (int)noFail.ModifyHpLostAfterOstyLate(Owner, 9, props, Enemy, null, DamagePreviewTiming.Poison), 9);
            noFail.ModifyHpLostAfterOstyLate(Owner, 9, props, Enemy, null, DamagePreviewTiming.None);
            noFail.ModifyHpLostAfterOstyLate(Owner, 1, props, Enemy, null, DamagePreviewTiming.Immediate);
            Check("Preview did not clear an armed cue", (bool)lim.GetValue(noFail)! ? 1 : 0, 1);
            await CreatureCmd.Damage(_context, Owner, 9, props, Enemy);
            Check("Actual No Fail damage leaves 1 HP", Owner.CurrentHp, 1);
            Check("Actual damage consumed the rescue cue", (bool)lim.GetValue(noFail)! ? 1 : 0, 0);
            await PowerCmd.Remove<NoFailModPower>(Owner);

            await CreatureCmd.SetCurrentHp(Owner, 5);
            var shell = await PowerCmd.Apply<UnforgivingShellPower>(_context, Owner, 1, Owner, null, silent:true)
                ?? throw new InvalidOperationException("Temporary shell was not applied.");
            Check("Immediate shell preview", (int)shell.ModifyHpLostBeforeOstyLate(Owner, 9, props, Enemy, null, DamagePreviewTiming.Immediate), light ? 1 : 0);
            Check("Future poison ignores expiring shell", (int)shell.ModifyHpLostBeforeOstyLate(Owner, 9, props, Enemy, null, DamagePreviewTiming.Poison), 9);
            for (var hit = 0; hit < 2; hit++) await CreatureCmd.Damage(_context, Owner, 9, props, Enemy);
            Check("Actual hits share the shell budget", Owner.CurrentHp, light ? 4 : 5);
        }
    }
}