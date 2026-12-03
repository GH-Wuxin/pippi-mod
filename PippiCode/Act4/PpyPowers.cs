using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;
using Pippi.PippiCode.Character;
using Pippi.PippiCode.Powers;

namespace Pippi.PippiCode.Act4;

public abstract class PpyPhasePower : PippiPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Single;
    public override string CustomPackedIconPath => PippiFourthAct.Images + IconFile + ".png";
    public override string CustomBigIconPath => PippiFourthAct.Images + "big/" + IconFile + ".png";
    protected abstract string IconFile { get; }
}

public sealed class PpyLifePower : PpyPhasePower
{
    protected override string IconFile => "ready";
    private Ppy Boss => (Ppy)Owner.Monster!;

    public override bool ShouldPowerBeRemovedAfterOwnerDeath() => false;
    public override bool ShouldStopCombatFromEnding() => IsMutable && (Boss.Phase < 3 || Boss.Rising);
    public override bool ShouldCreatureBeRemovedFromCombatAfterDeath(Creature creature) =>
        creature != Owner; // The final defeat also needs the live actor until the exit finishes.
    public override bool ShouldAllowHitting(Creature creature) => creature != Owner || !Boss.Rising;
    public override bool ShouldDieLate(Creature creature) => creature != Owner || Boss.PhaseActed;
    public override Task AfterPreventingDeath(Creature creature) =>
        creature == Owner && creature.IsDead ? CreatureCmd.SetCurrentHp(creature, 1) : Task.CompletedTask;

    public override decimal ModifyHpLostBeforeOstyLate(Creature target, decimal amount, ValueProp props,
        Creature? dealer, CardModel? cardSource) =>
        target == Owner && !Boss.PhaseActed ? Math.Min(amount, Math.Max(0, Owner.CurrentHp - 1)) : amount;

    public override Task AfterDeath(PlayerChoiceContext context, Creature creature, CardModel? source,
        bool wasRemovalPrevented, float deathAnimLength) =>
        creature == Owner && !wasRemovalPrevented ? Boss.Fallen() : Task.CompletedTask;

    public override Task BeforeCardPlayed(CardPlay cardPlay)
    {
        Boss.CapturePlay(cardPlay);
        return Task.CompletedTask;
    }

    public override Task AfterCardPlayed(PlayerChoiceContext context, CardPlay cardPlay)
    {
        Boss.RecordPlay(cardPlay);
        return Task.CompletedTask;
    }

    public override Task BeforeDamageReceived(PlayerChoiceContext context, Creature target, decimal amount,
        ValueProp props, Creature? dealer, CardModel? cardSource)
    {
        if (dealer == Owner && target.Side != Owner.Side)
            PpyPresentation.Contact(Boss, target);
        return Task.CompletedTask;
    }

    public override Task AfterDamageReceived(PlayerChoiceContext context, Creature target, DamageResult result,
        ValueProp props, Creature? dealer, CardModel? cardSource) =>
        target == Owner ? Boss.RecordHit(result, cardSource, dealer) : Task.CompletedTask;

    public override Task BeforeSideTurnStart(PlayerChoiceContext context, CombatSide side,
        IReadOnlyList<Creature> participants, ICombatState combatState) =>
        side == CombatSide.Enemy ? Boss.EnemyTurn() : Task.CompletedTask;

    public override bool TryModifyPowerAmountReceived(PowerModel canonicalPower, Creature target, decimal amount,
        Creature? applier, out decimal modifiedAmount)
    {
        modifiedAmount = amount;
        if (target != Owner || amount <= 0 || canonicalPower is HardenedShellPower ||
            canonicalPower.GetTypeForAmount(amount) != PowerType.Buff || !BanchoCombat.HasKick(Owner.CombatState))
            return false;

        modifiedAmount = Math.Ceiling(amount / 2);
        return true;
    }

    [HarmonyPatch(typeof(PowerModel), nameof(PowerModel.GetScaledAmountForMultiplayer))]
    private static class ScaleShellOnce
    {
        private static bool Prefix(PowerModel __instance, decimal amount, Creature target, ref decimal __result)
        {
            // ppy's amount is already derived from his multiplayer-scaled maximum HP.
            if (__instance is not HardenedShellPower || target.Monster is not Ppy)
                return true;
            __result = amount;
            return false;
        }
    }
}

public sealed class PpyTimingPower : PpyPhasePower
{
    private sealed class Mark(CardModel card, int beat)
    {
        internal CardModel Card { get; } = card;
        internal int Beat { get; } = beat;
        internal int Plays { get; set; }
        internal bool Resolved { get; set; }
        internal bool Failed { get; set; }
        internal CardPlay? Hit { get; set; }
    }

    private Dictionary<Player, Mark> _marks = [];
    protected override string IconFile => "timing";
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("Beat", 1)];
    private Mark? LocalMark => IsMutable && Owner.CombatState is { } combat &&
        LocalContext.GetMe(combat.RunState) is { } local ? _marks.GetValueOrDefault(local) : null;
    public override int DisplayAmount => LocalMark is { Resolved: false } mark ? mark.Beat : 0;

    protected override string SmartDescriptionLocKey
    {
        get
        {
            if (LocalMark is { Resolved: false } local)
            {
                DynamicVars["Beat"].BaseValue = local.Beat;
                return base.SmartDescriptionLocKey;
            }
            return Id.Entry + ".description";
        }
    }

    public override Task AfterApplied(Creature? applier, CardModel? cardSource)
    {
        _marks = [];
        return Task.CompletedTask;
    }

    public override async Task AfterPlayerTurnStartLate(PlayerChoiceContext context, Player player)
    {
        if (_marks.Remove(player, out var previous) && !previous.Resolved)
            await Miss(context, previous);
        if (!player.Creature.IsAlive || !Owner.IsAlive)
            return;
        var eligible = player.PlayerCombatState?.Hand.Cards.Where(c => !c.Keywords.Contains(CardKeyword.Unplayable)).ToArray();
        if (eligible is not { Length: > 0 })
            return;
        var rng = player.RunState.Rng.MonsterAi;
        var mark = new Mark(eligible[rng.NextInt(eligible.Length)], rng.NextInt(3) + 1);
        _marks[player] = mark;
        PpyPresentation.MarkCard(mark.Card, true);
        InvokeDisplayAmountChanged();
    }

    public override Task BeforeCardPlayed(CardPlay cardPlay)
    {
        if (!_marks.TryGetValue(cardPlay.Player, out var mark) || mark.Resolved)
            return Task.CompletedTask;

        mark.Plays++;
        if (mark.Plays == mark.Beat && cardPlay.Card == mark.Card)
        {
            mark.Hit = cardPlay;
            mark.Resolved = true;
            PpyPresentation.Cue((Ppy)Owner.Monster!, "perfect");
        }
        else if (mark.Plays == mark.Beat || cardPlay.Card == mark.Card)
        {
            mark.Failed = true;
            mark.Resolved = true;
        }

        if (mark.Resolved)
        {
            PpyPresentation.MarkCard(mark.Card, false);
            InvokeDisplayAmountChanged();
        }
        return Task.CompletedTask;
    }

    public override async Task AfterCardPlayed(PlayerChoiceContext context, CardPlay cardPlay)
    {
        if (!_marks.TryGetValue(cardPlay.Player, out var mark))
            return;
        if (mark.Hit == cardPlay)
            mark.Hit = null;
        if (mark.Failed)
        {
            mark.Failed = false;
            await Miss(context, mark);
        }
    }

    public override async Task BeforeSideTurnStart(PlayerChoiceContext context, CombatSide side,
        IReadOnlyList<Creature> participants, ICombatState combatState)
    {
        if (side != CombatSide.Enemy)
            return;
        foreach (var mark in _marks.Values.Where(m => !m.Resolved))
            await Miss(context, mark);
    }

    private async Task Miss(PlayerChoiceContext context, Mark mark)
    {
        mark.Resolved = true;
        PpyPresentation.MarkCard(mark.Card, false);
        if (!Owner.IsAlive)
            return;
        Flash();
        await PowerCmd.Apply<StrengthPower>(context, Owner, 5, Owner, null);
        InvokeDisplayAmountChanged();
    }

    private bool Benefits(CardModel? card, CardPlay? play) =>
        card is { IsMutable: true } && _marks.TryGetValue(card.Owner, out var mark) &&
        mark.Hit is { } hit && (play == hit || (play == null && hit.Card == card));

    public override decimal ModifyDamageMultiplicative(Creature? target, decimal amount, ValueProp props,
        Creature? dealer, CardModel? cardSource, CardPlay? cardPlay) =>
        Benefits(cardSource, cardPlay) ? 1.2m : 1m;

    public override decimal ModifyBlockMultiplicative(Creature target, decimal block, ValueProp props,
        CardModel? cardSource, CardPlay? cardPlay) => Benefits(cardSource, cardPlay) ? 1.2m : 1m;

    public override Task AfterRemoved(Creature oldOwner)
    {
        foreach (var mark in _marks.Values)
            PpyPresentation.MarkCard(mark.Card, false);
        return Task.CompletedTask;
    }
}

public sealed class PpyBanPower : PpyPhasePower
{
    protected override string IconFile => "ban";
}

public sealed class PpySpinnerPower : PpyPhasePower
{
    protected override string IconFile => "spin";
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("Per", 12)];
    public override int DisplayAmount => IsMutable && Owner.Monster is Ppy ppy ? ppy.SpinCircles : 0;
    public override Task AfterApplied(Creature? applier, CardModel? cardSource)
    {
        DynamicVars["Per"].BaseValue = ((Ppy)Owner.Monster!).Light ? 12 : 15;
        return Task.CompletedTask;
    }
    internal void Refresh() => InvokeDisplayAmountChanged();
}

public sealed class PpySpinBonusPower : PpyPhasePower
{
    protected override string IconFile => "bonus";
    public override decimal ModifyDamageMultiplicative(Creature? target, decimal amount, ValueProp props,
        Creature? dealer, CardModel? cardSource, CardPlay? cardPlay) => target == Owner ? 1.5m : 1m;
}

public sealed class PpyRankingPower : PpyPhasePower
{
    protected override string IconFile => "rank";
}

public sealed class PpyComboDrainPower : PpyPhasePower
{
    protected override string IconFile => "power";

    public override Task AfterPlayerTurnStartEarly(PlayerChoiceContext context, Player player)
    {
        if (PippiFight.For(player.Creature) is not { } fight || fight.Combo == 0)
            return Task.CompletedTask;
        int loss = Math.Min(fight.Combo, Amount);
        fight.Combo -= loss;
        player.Creature.GetPower<ComboPower>()?.NotifyComboChanged(-loss);
        PpyPresentation.ComboDrain((Ppy)Owner.Monster!, player.Creature);
        Flash();
        return Task.CompletedTask;
    }
}

public sealed class PpyDrainEnergyPower : PpyPhasePower
{
    protected override string IconFile => "energy_loss";
    public override PowerType Type => PowerType.Debuff;
    public override PowerStackType StackType => PowerStackType.Counter;

    public override async Task BeforeHandDraw(Player player, PlayerChoiceContext context, ICombatState combatState)
    {
        if (player.Creature != Owner)
            return;
        await PlayerCmd.LoseEnergy(Amount, player);
        await PowerCmd.Remove(this);
    }
}

public sealed class PpyScorePenaltyPower : PpyPhasePower
{
    private ModelId? _card;
    private bool _light;
    protected override string IconFile => "score_penalty";
    public override PowerType Type => PowerType.Debuff;
    protected override IEnumerable<DynamicVar> CanonicalVars => [new StringVar("Card", ""), new DynamicVar("Percent", 50)];
    protected override string SmartDescriptionLocKey => _card == null ? Id.Entry + ".description" : base.SmartDescriptionLocKey;

    internal void Mark(ModelId id, bool light)
    {
        _card = id;
        _light = light;
        ((StringVar)DynamicVars["Card"]).StringValue = ModelDb.GetById<CardModel>(id).Title;
        DynamicVars["Percent"].BaseValue = light ? 75 : 50;
        InvokeDisplayAmountChanged();
    }

    private bool Affects(CardModel? card) =>
        _card != null && card is { IsMutable: true } && card.Owner.Creature == Owner && card.Id == _card;

    public override bool TryModifyEnergyCostInCombatLate(CardModel card, decimal originalCost, out decimal modifiedCost)
    {
        modifiedCost = Affects(card) && originalCost >= 0 ? originalCost * 2 : originalCost;
        return modifiedCost != originalCost;
    }

    public override int ModifyXValue(CardModel card, int originalValue) =>
        Affects(card) && card.EnergyCost.CostsX ? originalValue / 2 : originalValue;

    public override decimal ModifyDamageMultiplicative(Creature? target, decimal amount, ValueProp props,
        Creature? dealer, CardModel? cardSource, CardPlay? cardPlay) => Affects(cardSource) ? (_light ? 0.75m : 0.5m) : 1m;

    public override Task AfterSideTurnEnd(PlayerChoiceContext context, CombatSide side, IEnumerable<Creature> participants) =>
        side == CombatSide.Player && participants.Contains(Owner) ? PowerCmd.Remove(this) : Task.CompletedTask;
}
