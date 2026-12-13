using MegaCrit.Sts2.Core.Commands;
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

namespace Pippi.PippiCode.Powers;

public sealed class ComboPower : PippiPower
{
    public const int DiscountThreshold = 100; // Retained name for external mod compatibility; this tier now draws.
    public const int BlockThreshold = 200;
    public const int LightEnergyThreshold = 250;
    public const int FasterDiscountThreshold = 500;
    public const int FullComboThreshold = 1000;
    internal const int MaximumCombo = 10_000;
    private const int AttackCombo = 20;
    private static readonly BaseLib.Utils.SpireField<CardPlay, int> LightDraw = new(() => 0);

    protected override string SmartDescriptionLocKey => IsMutable && Peppy.Active(Owner?.Player) ? Id.Entry + ".peppyDescription" :
        IsMutable && Owner?.Player?.GetRelic<Lazer>() is { IsMelted: false } ? Id.Entry + ".lazerDescription" : base.SmartDescriptionLocKey;

    protected override IEnumerable<IHoverTip> ExtraHoverTips
    {
        get
        {
            if (!IsMutable || Owner?.Player is not { } player || !LightMode.For(player)) yield break;
            string damage = Owner.HasPower<FullComboPower>() ? "fc" : "damage";
            string injury = Peppy.Active(player) ? "peppy" :
                player.GetRelic<Lazer>() is { IsMelted: false } ? "lazer" : "injury";
            var text = new LocString("gameplay_ui", "PIPPI_LIGHT_COMBO.detail");
            text.Add("Damage", new LocString("gameplay_ui", "PIPPI_LIGHT_COMBO." + damage).GetFormattedText());
            text.Add("Injury", new LocString("gameplay_ui", "PIPPI_LIGHT_COMBO." + injury).GetFormattedText());
            yield return new HoverTip(new LocString("gameplay_ui", "PIPPI_LIGHT_COMBO.title"), text, null);
        }
    }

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
            ? LightMode.For(Owner.Player) ? Owner.HasPower<FullComboPower>() ? 1.5m : 1m + Math.Min(20, fight.Combo / 25) / 100m
                : PippiBalanceRules.ComboMultiplier(fight.Combo) : 1m;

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
        if (fight.Combo < FullComboThreshold || fight.FullComboUnlocked)
            return;

        // An achievement, not a threshold aura: paying or losing Combo never revokes it.
        fight.FullComboUnlocked = true;
        await PowerCmd.Apply<FullComboPower>(choiceContext, Owner, 1, Owner, cardSource);
        await CreatureCmd.GainBlock(Owner, LightMode.For(Owner.Player) ? 12 : 30, ValueProp.Unpowered, null, fast: true);
    }

    public override async Task BeforeCardPlayed(CardPlay cardPlay)
    {
        if (LightMode.For(Owner.Player))
        {
            if (cardPlay.Player != Owner.Player || !PippiBalance.IsManual(cardPlay) || cardPlay.Card.Type != CardType.Attack ||
                PippiFight.For(Owner) is not { } fight || cardPlay.Player.PlayerCombatState is not { } state) return;
            var bonuses = PippiTurnBonuses.For(state);
            if (fight.Combo >= DiscountThreshold && !bonuses.ComboDrawUsed)
            {
                bonuses.ComboDrawUsed = true;
                LightDraw[cardPlay] = fight.Combo >= FasterDiscountThreshold ? 2 : 1;
            }
            if (fight.Combo >= LightEnergyThreshold && !bonuses.ComboEnergyUsed)
            {
                bonuses.ComboEnergyUsed = true;
                await PlayerCmd.GainEnergy(1, cardPlay.Player);
            }
            return;
        }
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
        if (cardPlay.Player != Owner.Player || !PippiBalance.IsManual(cardPlay) ||
            cardPlay.Card.Type != CardType.Attack || Owner.Player?.PlayerCombatState is not { } combat)
            return;

        bool light = LightMode.For(cardPlay.Player);
        int numberOne = Owner.GetPowerAmount<NumberOnePower>();
        await GainCombo(choiceContext, (light ? 10 : AttackCombo) + numberOne, cardPlay.Card);
        if (numberOne > 0)
            PippiPowerDisplay.Signal(Owner, PowerStyle.NumberOne);
        if (light)
        {
            int draw = LightDraw[cardPlay];
            LightDraw[cardPlay] = 0;
            if (draw > 0) await CardPileCmd.Draw(choiceContext, draw, cardPlay.Player);
            return;
        }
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
