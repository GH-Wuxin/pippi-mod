using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;
using Pippi.PippiCode.Character;
using Pippi.PippiCode.Relics;
using Pippi.PippiCode.Ancients;

namespace Pippi.PippiCode.Powers;

public sealed partial class ComboPower : PippiPower
{
    private int _towardDraw;
    private int _towardPp;
    private int _firstHitTurn = -1;
    public const int FullComboThreshold = 1000;
    internal const int MaximumCombo = 10_000;
    private const int AttackCombo = 20;

    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DynamicVar("ToDraw", PippiBalanceRules.ComboPerDraw)];

    protected override string SmartDescriptionLocKey
    {
        get
        {
            if (IsMutable && Owner?.Player is { } player)
            {
                if (!LightMode.For(player)) DynamicVars["ToDraw"].BaseValue = PippiBalanceRules.ComboPerDraw - _towardDraw;
                else if (Peppy.Active(player)) return Id.Entry + ".peppyDescription";
                else if (player.GetRelic<Lazer>() is { IsMelted: false }) return Id.Entry + ".lazerDescription";
            }
            return base.SmartDescriptionLocKey;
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
        if (Owner.Player?.PlayerCombatState != null && !LightMode.For(Owner.Player)) Chart.RefreshNormalPreviews();
        Owner.InvokePowerModified(this, change, silent: true);
    }

    internal Task GainFromCard(PlayerChoiceContext choiceContext, CardPlay cardPlay, int amount) =>
        cardPlay.Player == Owner.Player
            ? GainCombo(choiceContext, amount, cardPlay.Card) : Task.CompletedTask;

    internal Task GainCombo(PlayerChoiceContext choiceContext, int amount, CardModel? cardSource = null) =>
        AddCombo(choiceContext, amount, cardSource, refund: false);

    internal async Task AddCombo(PlayerChoiceContext choiceContext, int amount, CardModel? cardSource, bool refund)
    {
        if (amount <= 0 || PippiFight.For(Owner) is not { } fight)
            return;
        int before = fight.Combo;
        fight.Combo = (int)Math.Min(MaximumCombo, (long)before + amount);
        int gained = fight.Combo - before;
        if (gained <= 0) return;
        Act4.BanchoStats.Record(Owner.Player!, combo: fight.Combo);
        bool light = LightMode.For(Owner.Player);
        // Commit counters before a draw or power can recursively grant more Combo.
        int draws = light || refund ? 0 : PippiBalanceRules.ComboDraws(gained, ref _towardDraw);
        if (!light && !refund && Owner.GetPowerAmount<ComposePower>() is > 0 and var pp)
        {
            int rewards = PippiBalanceRules.ComboDraws(gained, ref _towardPp);
            if (rewards > 0) fight.AddPowerPp(PowerStyle.Composure, rewards * pp);
        }
        NotifyComboChanged(gained);
        if (light)
        {
            await Chart.ComboGainedForNumberOne(choiceContext, gained);
            if (fight.Combo >= 200 && !fight.ComboStrengthUnlocked)
            {
                fight.ComboStrengthUnlocked = true;
                await PowerCmd.Apply<StrengthPower>(choiceContext, Owner, 1, Owner, cardSource);
            }
        }
        if (fight.Combo >= FullComboThreshold && !fight.FullComboUnlocked)
        {
            fight.FullComboUnlocked = true;
            await PowerCmd.Apply<FullComboPower>(choiceContext, Owner, 1, Owner, cardSource);
        }
        if (draws > 0 && Owner.Player?.PlayerCombatState != null && !CombatManager.Instance.IsOverOrEnding)
            await CardPileCmd.Draw(choiceContext, draws, Owner.Player);
    }

    public override Task BeforeCardPlayed(CardPlay cardPlay)
    {
        if (cardPlay.Player == Owner.Player) Chart.Begin(cardPlay);
        return Task.CompletedTask;
    }

    public override async Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (cardPlay.Player != Owner.Player) return;
        if (LightMode.For(cardPlay.Player) && TwinDeckMarks.IsChart(cardPlay.Card))
            await Chart.OpenSong(choiceContext, cardPlay);
        if (LightMode.For(cardPlay.Player))
        {
            // A meter reset replaces this card's normal type payout. Separate
            // relic and power triggers can still start building a new meter.
            if (cardPlay.Card is Cards.KiaiTime or Cards.AscensionToHeaven) return;
            if (cardPlay.Card.Type == CardType.Attack)
            {
                // Keep the original after-play timing even if the card performed several attacks.
                int awards = 1;
                if (cardPlay.Player.GetRelic<DrumRoll>() is { IsMelted: false } roll)
                {
                    awards = Chart.Info(cardPlay).CompletedHits;
                    if (awards > 0) roll.Flash();
                }
                await GainCombo(choiceContext, 15 * awards, cardPlay.Card);
            }
            else if (cardPlay.Card.Type == CardType.Skill)
                await PowerCmd.Apply<BpmPower>(choiceContext, Owner,
                    cardPlay.Player.GetRelic<TabletStylus>() is { IsMelted: false } ? 10 : 5, Owner, cardPlay.Card);
            return;
        }
        if (cardPlay.Card.Type == CardType.Skill)
        {
            await PowerCmd.Apply<BpmPower>(choiceContext, Owner, 10, Owner, cardPlay.Card);
            return;
        }
        if (cardPlay.Card.Type != CardType.Attack) return;
        int contacts = Chart.Info(cardPlay).TargetHits;
        int turn = cardPlay.Player.PlayerCombatState!.TurnNumber;
        int numberOne = contacts > 0 && _firstHitTurn != turn ? Owner.GetPowerAmount<NumberOnePower>() : 0;
        if (contacts > 0) _firstHitTurn = turn;
        await GainCombo(choiceContext, (int)Math.Min(MaximumCombo, (long)AttackCombo * contacts + numberOne), cardPlay.Card);
        if (numberOne > 0) PippiPowerDisplay.Signal(Owner, PowerStyle.NumberOne);
    }

    public override Task AfterCurrentHpChanged(Creature creature, decimal delta) =>
        creature == Owner && delta < 0 && LightMode.For(Owner.Player)
            ? PippiFight.For(Owner)?.ApplyInjury(Owner, (int)-delta) ?? Task.CompletedTask
            : Task.CompletedTask;
}
