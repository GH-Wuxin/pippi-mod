using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;
using Pippi.PippiCode.Character;
using Pippi.PippiCode.Relics;

namespace Pippi.PippiCode.Powers;

public sealed class ComboPower : PippiPower
{
    public const int DiscountThreshold = 100;
    public const int BlockThreshold = 200;
    public const int FasterDiscountThreshold = 500;
    public const int FullComboThreshold = 1000;
    private const int ComboPerDamagePercent = 10;
    private const int AttackCombo = 10;
    private const int BlockPerCard = 3;

    protected override string SmartDescriptionLocKey => IsMutable && Peppy.Active(Owner?.Player) ? Id.Entry + ".peppyDescription" :
        IsMutable && Owner?.Player?.GetRelic<Lazer>() is { IsMelted: false } ? Id.Entry + ".lazerDescription" : base.SmartDescriptionLocKey;

    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;
    public override int DisplayAmount => IsMutable ? PippiFight.For(Owner)?.Combo ?? 0 : 0;
    public override string CustomPackedIconPath => $"{MainFile.ResPath}/images/ui/combo.tres";
    public override string CustomBigIconPath => CustomPackedIconPath;

    internal void NotifyComboChanged(int change)
    {
        InvokeDisplayAmountChanged();
        Owner.InvokePowerModified(this, change, silent: true);
    }

    public override decimal ModifyDamageMultiplicative(Creature? target, decimal amount, ValueProp props,
        Creature? dealer, CardModel? cardSource, CardPlay? cardPlay) =>
        dealer == Owner && (target is null || target.Side != Owner.Side) && PippiFight.For(Owner) is { } fight
            ? 1m + (fight.Combo / ComboPerDamagePercent) / 100m : 1m;

    public override Task AfterSideTurnEndLate(PlayerChoiceContext choiceContext, CombatSide side, IEnumerable<Creature> participants)
    {
        PippiFight.For(Owner)?.FreeXThisTurn.Clear();
        return Task.CompletedTask;
    }

    internal Task GainFromCard(PlayerChoiceContext choiceContext, CardPlay cardPlay, int amount)
    {
        if (cardPlay.Player != Owner.Player || PippiFight.For(Owner) is not { } fight ||
            !fight.Plays.TryGetValue(cardPlay, out var play) || fight.DamageRevision != play.DamageRevision)
            return Task.CompletedTask;

        return GainCombo(choiceContext, amount, cardPlay.Card);
    }

    internal async Task GainCombo(PlayerChoiceContext choiceContext, int amount, CardModel? cardSource = null)
    {
        if (amount <= 0 || PippiFight.For(Owner) is not { } fight)
            return;
        bool wasDiscounted = fight.NextCardDiscounted;
        fight.Combo += amount;
        NotifyComboChanged(amount);

        bool refreshCosts = wasDiscounted != fight.NextCardDiscounted;
        if (fight.Combo >= FullComboThreshold && Owner.GetPower<FullComboPower>() is null)
        {
            await PowerCmd.Apply<FullComboPower>(choiceContext, Owner, 1, Owner, cardSource);
            refreshCosts = true;
        }
        if (refreshCosts && Owner.Player is { } player)
            PippiFight.RefreshHandCosts(player);
    }

    public override bool TryModifyEnergyCostInCombatLate(CardModel card, decimal originalCost, out decimal modifiedCost)
    {
        modifiedCost = originalCost;
        if (card.Owner != Owner.Player || originalCost <= 0 || PippiFight.For(Owner) is not { } fight)
            return false;

        modifiedCost = fight.ApplyEnergyBenefit(originalCost);
        return modifiedCost != originalCost;
    }

    public override async Task BeforeCardPlayed(CardPlay cardPlay)
    {
        if (cardPlay.Player != Owner.Player || PippiFight.For(Owner) is not { } fight)
            return;

        bool hadDiscountTier = fight.Combo >= DiscountThreshold;
        fight.Plays[cardPlay] = (fight.DamageRevision, hadDiscountTier);
        if (!cardPlay.IsFirstInSeries)
            return;
        if (hadDiscountTier)
            CountDiscountPlay(fight, cardPlay.Player);
        if (fight.Combo < BlockThreshold)
            return;
        var turn = PippiTurnBonuses.For(cardPlay.Player.PlayerCombatState!);
        if (turn.ComboBlocksRemaining > 0)
        {
            turn.ComboBlocksRemaining--;
            await CreatureCmd.GainBlock(Owner, BlockPerCard, ValueProp.Unpowered, cardPlay, fast: true);
        }
    }

    public override async Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (cardPlay.Player != Owner.Player || PippiFight.For(Owner) is not { } fight ||
            !fight.Plays.Remove(cardPlay, out var play) || !cardPlay.IsFirstInSeries || fight.DamageRevision != play.DamageRevision)
            return;

        if (cardPlay.Card.Type == CardType.Attack)
            await GainCombo(choiceContext, AttackCombo + Owner.GetPowerAmount<NumberOnePower>(), cardPlay.Card);

        // A card can unlock the first discount tier during its own resolution.
        if (!play.HadDiscountTier && fight.Combo >= DiscountThreshold)
            CountDiscountPlay(fight, cardPlay.Player);
    }

    private static void CountDiscountPlay(PippiFight fight, Player player)
    {
        if (fight.Combo >= FullComboThreshold)
            return;
        bool usedDiscount = fight.NextCardDiscounted;
        fight.DiscountProgress = usedDiscount ? 0 : fight.DiscountProgress + 1;
        if (fight.NextCardDiscounted != usedDiscount)
            PippiFight.RefreshHandCosts(player);
    }
}
