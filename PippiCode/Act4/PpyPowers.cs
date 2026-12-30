using HarmonyLib;
using MegaCrit.Sts2.Core.Nodes.Cards;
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
    private string Extension => IconFile is "reading" or "rewind" ? ".svg" : ".png";
    public override string CustomPackedIconPath => PippiFourthAct.Images + IconFile + Extension;
    public override string CustomBigIconPath => PippiFourthAct.Images + "big/" + IconFile + Extension;
    protected abstract string IconFile { get; }
    protected bool Whitecar => IsMutable && Owner?.Monster is Ppy { Whitecar: true };
}

public sealed class PpyLifePower : PpyPhasePower
{
    protected override string IconFile => "ready";
    protected override string SmartDescriptionLocKey => Whitecar ? Id.Entry + ".whitecar" : base.SmartDescriptionLocKey;
    private Ppy Boss => (Ppy)Owner.Monster!;

    public override bool ShouldPowerBeRemovedAfterOwnerDeath() => false;
    public override bool ShouldPowerBeRemovedOnDeath(PowerModel power) =>
        !(power.Owner == Owner && Whitecar && Boss.Phase < 3 && power is ArtifactPower or RitualPower);
    public override bool ShouldDieLate(Creature creature) => creature != Owner || Boss.PhaseActed;
    public override Task AfterPreventingDeath(Creature creature) =>
        creature == Owner && creature.IsDead ? CreatureCmd.SetCurrentHp(creature, Boss.ReadyFloor) : Task.CompletedTask;

    public override decimal ModifyHpLostBeforeOstyLate(Creature target, decimal amount, ValueProp props,
        Creature? dealer, CardModel? cardSource, DamagePreviewTiming timing) =>
        target == Owner && !Boss.PhaseActed ? Math.Min(amount, Math.Max(0, Owner.CurrentHp - Boss.ReadyFloor)) : amount;
}

// CombatState dispatches hooks to the monster even when it has no powers.
// All four bars and the final exit must work independently of Ready.
public sealed partial class Ppy
{
    public override Task BeforeCombatStartLate()
    {
        if (Creature.CombatState?.Encounter is PpyEncounter) PpyDialogue.Meet(this);
        return Task.CompletedTask;
    }

    public override bool ShouldStopCombatFromEnding() => IsMutable && (Phase < 3 || Rising);
    public override bool ShouldCreatureBeRemovedFromCombatAfterDeath(Creature creature) =>
        creature != Creature; // The final defeat also needs the live actor until the exit finishes.
    public override bool ShouldAllowHitting(Creature creature) => creature != Creature || !Rising;

    public override Task AfterDeath(PlayerChoiceContext context, Creature creature, CardModel? source,
        bool wasRemovalPrevented, float deathAnimLength) =>
        creature == Creature && !wasRemovalPrevented ? Fallen(source) : Task.CompletedTask;

    public override Task BeforeCardPlayed(CardPlay cardPlay)
    {
        Banter.Played(cardPlay.Card);
        if (LightBoss) StartRecording(cardPlay);
        else CapturePlay(cardPlay);
        return Task.CompletedTask;
    }

    public override Task AfterCardPlayed(PlayerChoiceContext context, CardPlay cardPlay)
    {
        if (LightBoss) return FinishRecording(context, cardPlay);
        RecordPlay(cardPlay);
        return Task.CompletedTask;
    }

    public override Task AfterPowerAmountChanged(PlayerChoiceContext context, PowerModel power,
        decimal amount, Creature? applier, CardModel? cardSource)
    {
        if (LightBoss && amount > 0 && cardSource is { Type: CardType.Power })
            RecordEffect(cardSource, power, (int)amount);
        return Task.CompletedTask;
    }

    public override Task BeforeDamageReceived(PlayerChoiceContext context, Creature target, decimal amount,
        ValueProp props, Creature? dealer, CardModel? cardSource)
    {
        if (dealer == Creature && target.Side != Creature.Side)
            PpyPresentation.Contact(this, target);
        return Task.CompletedTask;
    }

    public override Task AfterDamageReceived(PlayerChoiceContext context, Creature target, DamageResult result,
        ValueProp props, Creature? dealer, CardModel? cardSource)
    {
        if (target == Creature) return RecordHit(result, cardSource, dealer);
        if (dealer == Creature) Banter.HitPlayer(target, result);
        return Task.CompletedTask;
    }

    public override async Task BeforeSideTurnStart(PlayerChoiceContext context, CombatSide side,
        IReadOnlyList<Creature> participants, ICombatState combatState)
    {
        if (side == CombatSide.Enemy) await EnemyTurn();
        else foreach (var power in SpinnerPause.Timers(combatState))
        {
            if (power is SaveMePower or NoFailModPower or TaintedPower)
                await power.BeforeSideTurnStart(context, side, participants, combatState);
        }
    }

    // Paused listeners cannot grant their benefit or deal damage. Advance
    // their expiry separately, reusing duration-only hooks where possible.
    public override async Task AfterSideTurnStart(CombatSide side, IReadOnlyList<Creature> participants,
        ICombatState combatState)
    {
        foreach (var power in SpinnerPause.Timers(combatState))
            if (power is BlurPower or ClarityPower or ReflectPower or PlatingPower or ConductorsBatonPower)
                await power.AfterSideTurnStart(side, participants, combatState);
    }

    public override async Task BeforeHandDraw(Player player, PlayerChoiceContext context, ICombatState combatState)
    {
        foreach (var power in SpinnerPause.Timers(combatState))
        {
            if (power.Owner.Player != player) continue;
            if (power is MarathonBlockPower or LightningRodPower or RadiancePower)
                await PowerCmd.Decrement(power);
            else if (power is NightcoreReservePower or DrawCardsNextTurnPower or EnergyNextTurnPower or
                     StarNextTurnPower or SummonNextTurnPower or ForegoneConclusionPower or NightmarePower)
                await PowerCmd.Remove(power);
        }
    }

    public override async Task AfterSideTurnEnd(PlayerChoiceContext context, CombatSide side,
        IEnumerable<Creature> participants)
    {
        foreach (var power in SpinnerPause.Timers(CombatState))
        {
            // In particular, keep the game's SkipNextDurationTick and temporary stat bookkeeping.
            if (power is WeakPower or FrailPower or VulnerablePower or IntangiblePower or DoubleDamagePower or
                NoBlockPower or NoDrawPower or NoEnergyGainPower or RetainHandPower or DebilitatePower or
                TemporaryStrengthPower or TemporaryDexterityPower or TemporaryFocusPower or TemporaryThornsPower or
                RagePower or FlameBarrierPower or ReboundPower or BurstPower or DuplicationPower or OneTwoPunchPower or
                KnockdownPower or RingingPower or TangledPower or ShadowmeldPower or ConquerorPower or ShrinkPower or
                AmnesiaPower or BorrowedTimePower or CoveredPower or InterceptPower or EncorePower or FlankingPower or
                SaveMePower or SwapCostPower or DoubletapPower or SpectatePower or PenDefensePower or AimLockPower or
                HarumachiCloverPower)
                await power.AfterSideTurnEnd(context, side, participants);
            else if (power is RegenPower or TheBombPower && participants.Contains(power.Owner))
                await PowerCmd.Decrement(power);
        }
    }

    public override bool TryModifyPowerAmountReceived(PowerModel canonicalPower, Creature target, decimal amount,
        Creature? applier, out decimal modifiedAmount)
    {
        modifiedAmount = amount;
        if (target != Creature || amount <= 0 || canonicalPower is HardenedShellPower ||
            canonicalPower.GetTypeForAmount(amount) != PowerType.Buff || !BanchoCombat.HasKick(Creature.CombatState))
            return false;

        modifiedAmount = Math.Ceiling(amount / 2);
        return true;
    }

    // Native Intangible decrements unconditionally at enemy turn end. Protect
    // only the turn of the grant so one stack covers exactly the next player turn.
    [HarmonyPatch(typeof(IntangiblePower), nameof(IntangiblePower.AfterSideTurnEnd))]
    private static class KeepFreshIntangible
    {
        private static bool Prefix(IntangiblePower __instance, CombatSide side, ref Task __result)
        {
            if (side != CombatSide.Enemy || __instance.Owner.Monster is not Ppy || !__instance.SkipNextDurationTick)
                return true;
            __instance.SkipNextDurationTick = false;
            __result = Task.CompletedTask;
            return false;
        }
    }

    [HarmonyPatch(typeof(ArtifactPower), nameof(ArtifactPower.GetScaledAmountForMultiplayer))]
    private static class FixedOpeningArtifact
    {
        private static void Postfix(Creature target, decimal amount, ref decimal __result)
        {
            if (target.Monster is Ppy { Whitecar: true } or Ppy { LightBoss: true, Phase: 3 }) __result = amount;
        }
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
        internal PpyTimingMarker? Marker { get; } = PpyTimingMarker.Begin(card, beat);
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
    internal bool Marks(CardModel card)=>LocalMark is {Resolved:false} mark && mark.Card==card;
    public override int DisplayAmount => LocalMark is { Resolved: false } mark ? mark.Beat : 0;

    protected override string SmartDescriptionLocKey
    {
        get
        {
            if (LocalMark is { Resolved: false } local)
            {
                DynamicVars["Beat"].BaseValue = local.Beat;
                return Whitecar ? Id.Entry + ".whitecarBeat" :
                    local.Plays + 1 == local.Beat ? Id.Entry + ".now" : base.SmartDescriptionLocKey;
            }
            return Id.Entry + (Whitecar ? ".whitecar" : ".description");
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
        var mark = new Mark(eligible[rng.NextInt(eligible.Length)], rng.NextInt(Whitecar ? 5 : 3) + 1);
        _marks[player] = mark;
        UpdatePreview(mark);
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
            mark.Marker?.Judge(!mark.Failed);
            InvokeDisplayAmountChanged();
        }
        else
        {
            mark.Marker?.Advance(mark.Plays);
            UpdatePreview(mark);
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
        mark.Marker?.Judge(false);
        if (!Owner.IsAlive)
            return;
        Flash();
        if (Whitecar) await PowerCmd.Apply<RitualPower>(context, Owner, 10, Owner, null);
        UpdatePreview(mark);
        InvokeDisplayAmountChanged();
    }

    private static void UpdatePreview(Mark mark)
    {
        if (mark.Card.Pile?.Type == PileType.Hand)
            NCard.FindOnTable(mark.Card, PileType.Hand)?.UpdateVisuals(PileType.Hand, CardPreviewMode.Normal);
    }

    private bool Benefits(CardModel? card, CardPlay? play) =>
        card is { IsMutable: true } && _marks.TryGetValue(card.Owner, out var mark) &&
        ((mark.Hit is { } hit && (play == hit || (play == null && hit.Card == card))) ||
            (play == null && !mark.Resolved && mark.Card == card && mark.Plays + 1 == mark.Beat));

    public override decimal ModifyDamageMultiplicative(Creature? target, decimal amount, ValueProp props,
        Creature? dealer, CardModel? cardSource, CardPlay? cardPlay) =>
        Benefits(cardSource, cardPlay) ? 1.2m : 1m;

    public override decimal ModifyBlockMultiplicative(Creature target, decimal block, ValueProp props,
        CardModel? cardSource, CardPlay? cardPlay) => Benefits(cardSource, cardPlay) ? 1.2m : 1m;

    public override Task AfterRemoved(Creature oldOwner)
    {
        foreach (var mark in _marks.Values)
        {
            mark.Resolved = true;
            mark.Marker?.Cancel();
            UpdatePreview(mark);
        }
        return Task.CompletedTask;
    }
}

public sealed class PpyBanPower : PpyPhasePower
{
    protected override string IconFile => "ban";
    protected override string SmartDescriptionLocKey => Whitecar ? Id.Entry + ".whitecar" : base.SmartDescriptionLocKey;
    public override bool ShouldPowerBeRemovedAfterOwnerDeath() => false;
}

public sealed class PpyReadingPower : PpyPhasePower
{
    protected override string IconFile => "reading";
    private HashSet<Player> _played = [];

    public override Task AfterApplied(Creature? applier, CardModel? cardSource)
    {
        _played = [];
        return Task.CompletedTask;
    }

    private static void Refresh(Player player)
    {
        if (player.PlayerCombatState is { } state)
            foreach (var card in state.Hand.Cards.ToArray()) card.InvokeEnergyCostChanged();
    }

    public override Task BeforeSideTurnStart(PlayerChoiceContext context, CombatSide side,
        IReadOnlyList<Creature> participants, ICombatState combatState)
    {
        if (side == CombatSide.Player)
            foreach (var target in participants)
                if (target.Player is { } player && _played.Remove(player)) Refresh(player);
        return Task.CompletedTask;
    }

    public override Task BeforeCardPlayed(CardPlay play)
    {
        if (CombatState.CurrentSide == CombatSide.Player && !BanchoBan.Blocks(play.Player, 1) && _played.Add(play.Player))
        {
            Flash();
            Refresh(play.Player);
            PpyPresentation.Read((Ppy)Owner.Monster!, play.Player);
        }
        return Task.CompletedTask;
    }

    public override bool TryModifyEnergyCostInCombatLate(CardModel card, decimal originalCost, out decimal modifiedCost)
    {
        modifiedCost = card.IsMutable && _played.Contains(card.Owner) && originalCost >= 0 && !card.EnergyCost.CostsX
            ? originalCost + 1 : originalCost;
        return modifiedCost != originalCost;
    }

    public override Task AfterRemoved(Creature oldOwner)
    {
        var players = _played;
        _played = [];
        foreach (var player in players) Refresh(player);
        return Task.CompletedTask;
    }
}

public sealed class PpyRewindPower : PpyPhasePower
{
    protected override string IconFile => "rewind";
    public override int DisplayAmount => IsMutable && Owner?.Monster is Ppy boss &&
        Owner.CombatState is { } combat && LocalContext.GetMe(combat) is { } me ? boss.Progress(me) : 0;
    internal void Step() => InvokeDisplayAmountChanged();
}

public sealed class PpyDeveloperPower : PpyPhasePower
{
    private const int Interval = 3;
    private int _remaining = Interval;
    protected override string IconFile => "rank";
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("Growth", 10)];
    public override int DisplayAmount => _remaining;

    public override Task AfterApplied(Creature? applier, CardModel? cardSource)
    {
        _remaining = Interval;
        DynamicVars["Growth"].BaseValue = CombatState.Players.Count switch
        {
            1 => 10,
            2 => 8,
            3 => 9,
            4 => 12,
            _ => 15
        };
        return Task.CompletedTask;
    }

    public override async Task BeforeSideTurnStart(PlayerChoiceContext context, CombatSide side,
        IReadOnlyList<Creature> participants, ICombatState combatState)
    {
        if (side != CombatSide.Player || !Owner.IsAlive) return;
        if (--_remaining == 0)
        {
            _remaining = Interval;
            // One shared HP bar. Grow from its current maximum without also healing.
            int before = Owner.MaxHp;
            decimal next = Math.Ceiling(before * (100m + DynamicVars["Growth"].BaseValue) / 100m);
            await CreatureCmd.SetMaxHp(Owner, Math.Min(int.MaxValue, next));
            if (Owner.MaxHp > before && Owner.Monster is Ppy boss && Owner.IsAlive)
                PpyPresentation.GrowMaxHp(boss, Owner.MaxHp - before);
        }
        InvokeDisplayAmountChanged();
    }
}

public sealed class PpySpinnerPower : PpyPhasePower
{
    protected override string IconFile => "spin";
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("Left", 0)];
    private Ppy? Boss => IsMutable ? Owner?.Monster as Ppy : null;
    public override int DisplayAmount => Boss?.SpinLeft ?? 0;
    protected override string SmartDescriptionLocKey
    {
        get
        {
            if (Boss is not { IsSpinning:true } boss) return Id.Entry + ".description";
            if (boss.LightBoss) return Id.Entry + ".smartDescription.light";
            DynamicVars["Left"].BaseValue = boss.SpinLeft;
            return boss.SpinCircles >= 3 ? Id.Entry + ".attack" : base.SmartDescriptionLocKey;
        }
    }
    internal void CompleteLap() => Flash();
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
        return ComboDividendPower.Lost(player.Creature, loss);
    }
}

public sealed class PpyDrainEnergyPower : PpyPhasePower
{
    protected override string IconFile => "energy_loss";
    public override PowerType Type => PowerType.Debuff;
    public override PowerStackType StackType => PowerStackType.Counter;

    private bool ReducesDraw => IsMutable && Pippi.PippiCode.Difficulty.PippiChallengeModes.Whitecar(Owner?.CombatState?.RunState);
    protected override string SmartDescriptionLocKey => ReducesDraw ? Id.Entry + ".whitecar" : base.SmartDescriptionLocKey;

    public override async Task BeforeHandDraw(Player player, PlayerChoiceContext context, ICombatState combatState)
    {
        if (player.Creature != Owner) return;
        await PlayerCmd.LoseEnergy(Amount, player);
        if (!ReducesDraw) await PowerCmd.Remove(this);
    }

    public override decimal ModifyHandDraw(Player player, decimal count) =>
        player.Creature == Owner && ReducesDraw ? count - 3 : count;

    public override Task AfterPlayerTurnStart(PlayerChoiceContext context, Player player) =>
        player.Creature == Owner ? PowerCmd.Remove(this) : Task.CompletedTask;
}

public sealed class PpyScorePenaltyPower : PpyPhasePower
{
    private ModelId? _card;
    protected override string IconFile => "score_penalty";
    public override PowerType Type => PowerType.Debuff;
    protected override IEnumerable<DynamicVar> CanonicalVars => [new StringVar("Card", "")];
    protected override string SmartDescriptionLocKey => _card == null ? Id.Entry + ".description" : base.SmartDescriptionLocKey;

    internal void Mark(ModelId id)
    {
        _card = id;
        ((StringVar)DynamicVars["Card"]).StringValue = ModelDb.GetById<CardModel>(id).Title;
        UpdateCosts(Owner);
        InvokeDisplayAmountChanged();
    }

    private bool Affects(CardModel? card) =>
        _card != null && card is { IsMutable: true } && card.Owner.Creature == Owner && card.Id == _card;

    public override bool TryModifyEnergyCostInCombatLate(CardModel card, decimal originalCost, out decimal modifiedCost)
    {
        modifiedCost = Affects(card) && !card.EnergyCost.CostsX && originalCost >= 0 ? originalCost + 1 : originalCost;
        return modifiedCost != originalCost;
    }

    private static void UpdateCosts(Creature owner)
    {
        if (owner.Player?.PlayerCombatState is { } combat)
            foreach (var card in combat.Hand.Cards.ToArray()) card.InvokeEnergyCostChanged();
    }
    public override Task AfterRemoved(Creature oldOwner)
    {
        _card = null;
        UpdateCosts(oldOwner);
        return Task.CompletedTask;
    }
    public override Task AfterSideTurnEnd(PlayerChoiceContext context, CombatSide side, IEnumerable<Creature> participants) =>
        side == CombatSide.Player && participants.Contains(Owner) ? PowerCmd.Remove(this) : Task.CompletedTask;
}
