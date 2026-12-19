using BaseLib.Abstracts;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models;
using Pippi.PippiCode.Powers;
using PippiModel = Pippi.PippiCode.Character.Pippi;

namespace Pippi.PippiCode.Cards;

public sealed class Vibro() : PippiCard(1, CardType.Power, CardRarity.Ancient, TargetType.Self), ITomeCard
{
    CharacterModel ITomeCard.TomeCharacter => ModelDb.Character<PippiModel>();

    protected override IEnumerable<CardKeyword> StandardKeywords => Light ? [CardKeyword.Retain] : [];
    protected override IEnumerable<IHoverTip> ExtraHoverTips
    {
        get
        {
            yield return HoverTipFactory.FromPower<BpmPower>();
            yield return HoverTipFactory.FromPower<ComboPower>();
            if (Light) yield return HoverTipFactory.FromPower<KeySequencePower>();
        }
    }

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        // Snapshot after payment, before BPM milestones or Full Combo can award bonuses.
        var owner = Owner.Creature;
        if (!Light)
        {
            await PowerCmd.Apply<VibroPower>(context, owner, 1, owner, this);
            return;
        }
        int energy = Owner.PlayerCombatState!.Energy;
        int combo = CurrentCombo;
        var buffs = owner.Powers.Where(p => p.Amount > 0 && p.TypeForCurrentAmount == PowerType.Buff &&
            p.StackType == PowerStackType.Counter &&
            p is not (ComboPower or PippiChallengeIndicatorPower or HarumachiCloverPower or UnforgivingShellPower) &&
            (p is BpmPower or KeySequencePower))
            .Select(p => (Power: p, Gain: p is KeySequencePower ? Math.Min(p.Amount, int.MaxValue - p.Amount) : p.Amount))
            .ToArray();

        await PlayerCmd.GainEnergy(energy, Owner);
        foreach (var (power, amount) in buffs)
            if (amount > 0 && owner.Powers.Contains(power))
                await PowerCmd.ModifyAmount(context, power, amount, owner, this);
        if (combo > 0 && owner.GetPower<ComboPower>() is { } counter)
            await counter.GainCombo(context, combo, this);
    }

    protected override void UpgradeStandard() => AddKeyword(CardKeyword.Innate);
}
