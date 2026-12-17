using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;
using Pippi.PippiCode.Character;
using Pippi.PippiCode.Relics;
using Pippi.PippiCode.Ancients;

namespace Pippi.PippiCode.Powers;

public sealed partial class ComboPower : PippiPower
{
    public const int DiscountThreshold = 100; // Retained name for external mod compatibility; this tier now draws.
    public const int BlockThreshold = 200;
    public const int LightEnergyThreshold = 250;
    public const int FasterDiscountThreshold = 500;
    public const int FullComboThreshold = 1000;
    internal const int MaximumCombo = 10_000;
    private const int AttackCombo = 20;

    protected override string SmartDescriptionLocKey => IsMutable && Peppy.Active(Owner?.Player) ? Id.Entry + ".peppyDescription" :
        IsMutable && Owner?.Player?.GetRelic<Lazer>() is { IsMelted: false } ? Id.Entry + ".lazerDescription" : base.SmartDescriptionLocKey;

    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;
    public override int DisplayAmount => IsMutable ? PippiFight.For(Owner)?.Combo ?? 0 : 0;
    public override string CustomPackedIconPath => $"{MainFile.ResPath}/images/ui/combo.tres";
    public override string CustomBigIconPath => CustomPackedIconPath;

    internal void NotifyComboChanged(int change)
    {
        if (change > 0 && DisplayAmount >= 10000 && DisplayAmount - change < 10000)
            Act4.PpyBanter.For(Owner)?.Combo();
        InvokeDisplayAmountChanged();
        Owner.InvokePowerModified(this, change, silent: true);
    }

    public override decimal ModifyDamageMultiplicative(Creature? target, decimal amount, ValueProp props,
        Creature? dealer, CardModel? cardSource, CardPlay? cardPlay) =>
        dealer == Owner && (target is null || target.Side != Owner.Side) && PippiFight.For(Owner) is { } fight
            ? LightMode.For(Owner.Player) ? 1m : PippiBalanceRules.ComboMultiplier(fight.Combo) : 1m;

    internal Task GainFromCard(PlayerChoiceContext choiceContext, CardPlay cardPlay, int amount) =>
        cardPlay.Player == Owner.Player
            ? GainCombo(choiceContext, amount, cardPlay.Card) : Task.CompletedTask;

    internal async Task GainCombo(PlayerChoiceContext choiceContext, int amount, CardModel? cardSource = null)
    {
        if (amount <= 0 || PippiFight.For(Owner) is not { } fight)
            return;
        int before = fight.Combo;
        fight.Combo = (int)Math.Min(MaximumCombo, (long)before + amount);
        if (fight.Combo != before)
            NotifyComboChanged(fight.Combo - before);
        if (before < 100 && fight.Combo >= 100 && LightMode.For(Owner.Player))
            await Chart.TriggerHundred(choiceContext);
        if (LightMode.For(Owner.Player) && fight.Combo >= 200 && !fight.ComboStrengthUnlocked)
        {
            fight.ComboStrengthUnlocked = true;
            await PowerCmd.Apply<StrengthPower>(choiceContext, Owner, 1, Owner, cardSource);
        }
        if (fight.Combo < FullComboThreshold || fight.FullComboUnlocked)
            return;

        // An achievement, not a threshold aura: paying or losing Combo never revokes it.
        fight.FullComboUnlocked = true;
        await PowerCmd.Apply<FullComboPower>(choiceContext, Owner, 1, Owner, cardSource);
        if (!LightMode.For(Owner.Player))
            await CreatureCmd.GainBlock(Owner, 30, ValueProp.Unpowered, null, fast: true);
    }

    public override async Task BeforeCardPlayed(CardPlay cardPlay)
    {
        if (cardPlay.Player == Owner.Player) Chart.Begin(cardPlay);
        if (LightMode.For(Owner.Player)) return;
        if (cardPlay.Player != Owner.Player || !PippiBalance.FirstResolution(cardPlay) ||
            PippiFight.For(Owner) is not { Combo: >= BlockThreshold } ||
            cardPlay.Player.PlayerCombatState is not { } combat)
            return;
        var turn = PippiTurnBonuses.For(combat);
        if (!turn.ComboEnergyUsed)
        {
            turn.ComboEnergyUsed = true;
            await PlayerCmd.GainEnergy(1, cardPlay.Player);
        }
        if (cardPlay.IsAutoPlay || turn.ComboBlocksRemaining <= 0)
            return;
        turn.ComboBlocksRemaining--;
        if (await PippiCombatAnimations.GainBlockWithCustomVisual(Owner, 3, cardPlay, fast: true) > 0m)
            PippiCombatAnimations.FlashComboGuard(Owner);
    }

    public override async Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (cardPlay.Player != Owner.Player) return;
        if (LightMode.For(cardPlay.Player))
        {
            if (cardPlay.Card.Type == CardType.Attack)
            {
                // Keep the original after-play timing even if the card performed several attacks.
                int awards = 1;
                if (cardPlay.Player.GetRelic<DrumRoll>() is { IsMelted: false } roll)
                {
                    awards = Chart.Info(cardPlay).TargetHits;
                    if (awards > 0) roll.Flash();
                }
                await GainCombo(choiceContext, 10 * awards, cardPlay.Card);
            }
            else if (cardPlay.Card.Type == CardType.Skill)
                await PowerCmd.Apply<BpmPower>(choiceContext, Owner,
                    cardPlay.Player.GetRelic<TabletStylus>() is { IsMelted: false } ? 10 : 5, Owner, cardPlay.Card);
            return;
        }
        if (!PippiBalance.IsManual(cardPlay) ||
            cardPlay.Card.Type != CardType.Attack || Owner.Player?.PlayerCombatState is not { } combat)
            return;

        int numberOne = Owner.GetPowerAmount<NumberOnePower>();
        await GainCombo(choiceContext, AttackCombo + numberOne, cardPlay.Card);
        if (numberOne > 0)
            PippiPowerDisplay.Signal(Owner, PowerStyle.NumberOne);
        var turn = PippiTurnBonuses.For(combat);
        if (turn.ComboDrawUsed || PippiFight.For(Owner) is not { Combo: >= DiscountThreshold } fight)
            return;
        turn.ComboDrawUsed = true;
        await CardPileCmd.Draw(choiceContext, fight.Combo >= FasterDiscountThreshold ? 2 : 1, cardPlay.Player);
    }

    public override Task AfterDamageGiven(PlayerChoiceContext choiceContext, Creature? dealer, DamageResult result,
        ValueProp props, Creature target, CardModel? cardSource)
    {
        if (target == Owner && result.Receiver == Owner && result.UnblockedDamage > 0 &&
            (dealer?.Side == CombatSide.Enemy || cardSource?.Type is CardType.Status or CardType.Curse ||
                (dealer is null && cardSource is null)))
            return PippiFight.For(Owner)?.ApplyInjury(Owner) ?? Task.CompletedTask;
        return Task.CompletedTask;
    }
}
