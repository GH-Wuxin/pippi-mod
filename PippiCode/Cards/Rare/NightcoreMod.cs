using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using Pippi.PippiCode.Character;
using Pippi.PippiCode.Powers;

namespace Pippi.PippiCode.Cards;

public sealed class NightcoreMod() : PippiModCard(3, CardType.Skill, TargetType.Self)
{
    protected override IEnumerable<CardKeyword> StandardKeywords => [CardKeyword.Exhaust];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        var owner = Owner.Creature;
        int combo = CurrentCombo;
        // Capture the original amounts before BPM milestones and FC award new bonuses.
        var buffs = owner.Powers.Where(p => p.Amount > 0 && p.TypeForCurrentAmount == PowerType.Buff &&
            p.StackType == PowerStackType.Counter && p is not (ComboPower or PippiChallengeIndicatorPower or HarumachiCloverPower or UnforgivingShellPower) &&
            (!Light || p is BpmPower or KeySequencePower)).Select(p => (Power: p, Gain: p is KeySequencePower ? Math.Min(p.Amount, int.MaxValue - p.Amount) : p.Amount)).ToArray();
        await PlayerCmd.GainEnergy(Owner.PlayerCombatState!.Energy, Owner);
        foreach (var (power, amount) in buffs)
            if (amount > 0 && owner.Powers.Contains(power))
                await PowerCmd.ModifyAmount(context, power, amount, owner, this);
        if (combo > 0 && owner.GetPower<ComboPower>() is { } counter)
            await counter.GainCombo(context, combo, this);
        PippiPowerDisplay.Signal(owner, PowerStyle.Nightcore);
    }

    protected override void UpgradeStandard()
    {
        if (!GeneratedByModForm) RemovePrintedExhaust();
    }
}
