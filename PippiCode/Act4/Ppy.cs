using BaseLib.Abstracts;
using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.CardPools;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.ValueProps;
using Pippi.PippiCode.Character;
using Pippi.PippiCode.Difficulty;
using Pippi.PippiCode.Powers;

namespace Pippi.PippiCode.Act4;

public sealed partial class Ppy : CustomMonsterModel
{
    private static readonly Action<MoveState, IReadOnlyList<AbstractIntent>> SetIntents =
        AccessTools.PropertySetter(typeof(MoveState), nameof(MoveState.Intents))
            .CreateDelegate<Action<MoveState, IReadOnlyList<AbstractIntent>>>();
    private PpyBanter? _banter;
    internal PpyBanter Banter => _banter ??= new PpyBanter(this);
    private ActionExecutor? _executor;
    private MoveState _rise = null!;
    private MoveState _spinFinish = null!;
    private Dictionary<Player, Dictionary<ModelId, long>> _scores = [];
    private Dictionary<CardModel, List<int>> _replayHits = [];
    private List<AttackRecord> _thisTurn = [];
    private AttackRecord[] _lastTurn = [];
    private int _banLines;
    private bool _banPending;
    private GameAction? _banAction;
    private bool _forcedTurn;
    private int _spinWindow;
    private long _spinDamage;

    internal int Phase { get; private set; }
    internal bool PhaseActed { get; private set; }
    internal bool Rising { get; private set; }
    internal bool BanActive { get; private set; }
    internal bool RankingActive { get; private set; }
    internal bool SpinBonus { get; private set; }
    internal bool IsSpinning => _spinWindow != 0;
    internal bool ForcedTurn => _forcedTurn;
    internal bool LightBoss => Light && !Whitecar;
    private decimal _spinDegrees;
    // Keep fractional degrees across hits. Correct repeating fractions (e.g. five players)
    // only when reading the dial so the animation and the lap share the same boundary.
    private int SpinDegrees => (int)decimal.Round(_spinDegrees, 12);
    private static int HitsPerLap(int alive) => alive switch
    {
        <= 1 => 8,
        2 => 18,
        3 => 30,
        _ => 50 + 20 * (alive - 4)
    };
    internal int SpinCircles => LightBoss ? SpinDegrees / 360 : Math.Min(4, (int)(_spinDamage / SpinUnit));
    internal int SpinLeft => LightBoss ? 0 : (int)Math.Max(0, (SpinCircles < 3 ? 3 : 4) * SpinUnit - _spinDamage);
    internal bool Light => LightMode.Current;
    internal int SpinPercent => Whitecar ? 12 : 15;
    private int SpinUnit => Math.Max(1, (int)Math.Ceiling(Creature.MaxHp * SpinPercent / 100m));
    internal bool Whitecar => PippiChallengeModes.Whitecar(RunManager.Instance.DebugOnlyGetState());
    internal int ReadyFloor => Whitecar ? Creature.MaxHp - Creature.MaxHp / 10 : Light ? Creature.MaxHp - Creature.MaxHp / 2 : 1;
    private int OpeningDamage => Whitecar ? 108 : Light ? 24 : 32;
    private int FinishDamage => Whitecar ? 72 : Light ? 12 : 20;
    private int SpinHeavy => Whitecar ? 180 : Light ? 58 : 100;
    internal const int CalibrateStrength = 12;
    internal const int StatDrains = 6;
    private int WarmupHits => Whitecar ? 18 : Light ? 10 : 12;
    private int TimingDamage => Whitecar ? 6 : Light ? 3 : 4;
    private int TimingHits => Whitecar ? 16 : Light ? 10 : 12;
    private int TimingHeavy => Whitecar ? 160 : Light ? 42 : 80;
    private int StatusCount => Whitecar ? 10 : 5;
    private int AccelerateDamage => Whitecar ? 100 : Light ? 38 : 70;
    private int RankDamage => Whitecar ? 5 : Light ? 6 : 4;
    private int RankHits => Whitecar ? 16 : Light ? 8 : 12;
    private decimal HeavyBase
    {
        get
        {
            decimal strength = Creature.GetPowerAmount<StrengthPower>() - Creature.GetPowerAmount<OopartPower>();
            decimal multiplier = Whitecar ? 10m * Creature.GetPowerAmount<RitualPower>() : Light ? 10 : 7;
            // The native attack and intent both apply effective Strength once after this base.
            return Math.Max(0, strength) * multiplier - strength;
        }
    }

    public override int MinInitialHp => BaseHealth(0, Light);
    public override int MaxInitialHp => MinInitialHp;
    public override string CustomVisualPath => MainFile.ResPath + "/scenes/act4/ppy.tscn";
    public override bool ShouldFadeAfterDeath => false;
    public override bool ShouldDisappearFromDoom => false;
    public override bool HasDeathSfx => false;
    public override bool ShouldShowInCompendium => true;

    protected override void DeepCloneFields()
    {
        base.DeepCloneFields();
        _banter = null;
        _scores = [];
        _tapes = [];
        _replayHits = [];
        _thisTurn = [];
    }

    internal static int BaseHealth(int phase, bool light) => (phase, light) switch
    {
        (0, true) => 300, (1, true) => 400, (2, true) => 500, (3, true) => 600,
        (0, false) => 800, (1, false) => 1100, (2, false) => 1400, (3, false) => 1700,
        _ => throw new ArgumentOutOfRangeException(nameof(phase))
    };

    public override async Task AfterAddedToRoom()
    {
        await base.AfterAddedToRoom();
        _executor = RunManager.Instance.ActionExecutor;
        _executor.AfterActionExecuted += FinishBannedTurn;
        if (CombatState.Encounter is PpyEncounter) Banter.Start();
        await Grant<PpyLifePower>(1);
        if (Whitecar) await StartBan();
        else if (LightBoss) await Grant<PpyReadingPower>(1);
        else await Grant<PpyTimingPower>(1);
        await Act4Settings.ApplyOpeningStats(CombatState);
        PpyPresentation.Initialize(this);
    }

    public override void BeforeRemovedFromRoom()
    {
        if (_executor != null)
            _executor.AfterActionExecuted -= FinishBannedTurn;
        _executor = null;
        base.BeforeRemovedFromRoom();
    }

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var phase1 = new[]
        {
            Move("WARMUP", async targets => { await Attack(targets, OpeningDamage); await Grant<ArtifactPower>(Whitecar ? 128 : Light ? 6 : 24); },
                new SingleAttackIntent(OpeningDamage), new BuffIntent()),
            Move("CALIBRATE", Calibrate, Whitecar ? [new DebuffIntent(), new BuffIntent(), new DefendIntent()] : [new DefendIntent()]),
            Move("WARMUP_STREAM", targets => Attack(targets, 1, WarmupHits), new MultiAttackIntent(1, () => WarmupHits)),
            Move("CLEAR_WARMUP", ClearWarmup, Whitecar ? [new BuffIntent(), new HealIntent(), new DebuffIntent()] : [new BuffIntent()]),
            Move("WARMUP_FINISH", async targets => { await Attack(targets, FinishDamage, gesture: "drive"); await FinishBuff(); },
                new SingleAttackIntent(FinishDamage), new BuffIntent())
        };
        var phase2 = new[]
        {
            Move("ENERGY_DOWN", targets => TapSetup(targets, false), Whitecar ? [new DebuffIntent()] : [new DefendIntent()]),
            Move("TIMING_STREAM", targets => Attack(targets, TimingDamage, TimingHits), new MultiAttackIntent(TimingDamage, () => TimingHits)),
            Move("REPLAY", PlayReplay, new StunIntent()),
            Move("TIMING_HEAVY", targets => Attack(targets, TimingHeavy, heavy: true), new SingleAttackIntent(TimingHeavy)),
            Move("TIMING_STATUS", targets => AddStatuses(targets, StatusCount), new StatusIntent(StatusCount))
        };
        var timingOpening = Whitecar
            ? Move("TIMING_OPEN", targets => TapSetup(targets, true), new BuffIntent(), new DebuffIntent())
            : Move("TIMING_OPEN", PlayReplay, new StunIntent());
        timingOpening.FollowUpState = phase2[1];

        _spinFinish = Move("SPIN_FINISH", FinishSpin, new SingleAttackIntent(Light ? 34 : 60), new HealIntent());
        var phase3 = new[]
        {
            Move("SPIN_OPEN", SpinStart, new BuffIntent(), new ShuffleIntent(Whitecar ? 6 : 4, Whitecar ? "SPIN_WHITE" : "SPIN")),
            Move("SPIN_ACCELERATE", SpinAccelerate, Whitecar
                ? [new SingleAttackIntent(AccelerateDamage), new BuffIntent()] : [new SingleAttackIntent(AccelerateDamage)]),
            _spinFinish,
            Move("SPIN_HEAVY", targets => Attack(targets, SpinHeavy, heavy: true), new SingleAttackIntent(SpinHeavy))
        };
        var phase4 = new[]
        {
            Move("RANK_REPEAT", async _ => { await PpyPresentation.Move(this, "boost"); await RankBuff(2); }, new BuffIntent()),
            Move("RANK_STREAM", RankStream, Whitecar
                ? [new MultiAttackIntent(RankDamage, () => RankHits), new DebuffIntent()]
                : [new MultiAttackIntent(RankDamage, () => RankHits)]),
            Move("UNBAN", Unban, new DebuffIntent()),
            Move("RANK_HEAVY", RankHeavy, Whitecar
                ? [new SingleAttackIntent(() => HeavyBase), new DebuffIntent()]
                : [new SingleAttackIntent(() => HeavyBase)]),
            Move("RANK_CLEANSE", Transfer, new DebuffIntent(), new BuffIntent()),
            Move("RANK_SHIELD", RankShield, Whitecar ? [new DefendIntent(), new BuffIntent()] : [new DefendIntent()])
        };
        var rankOpening = Move("RANK_OPEN", OpenRanking, new BuffIntent(), new DebuffIntent());
        rankOpening.FollowUpState = phase4[1];

        if (LightBoss)
        {
            phase1 = [phase1[0], Move("CALIBRATE", async t =>
            {
                await Calibrate(t);
                if (Creature.IsAlive) await Attack(t, 1, WarmupHits);
            }, new DefendIntent(), new MultiAttackIntent(1, () => WarmupHits)), phase1[3], phase1[4]];
            phase2 = [
                phase2[1],
                phase2[3],
                Move("ENERGY_DOWN", async t =>
                {
                    await Attack(t, 16, gesture: "drive");
                    if (Rising || Creature.IsDead) return;
                    await Block(40);
                    await Grant<StrengthPower>(1);
                }, new SingleAttackIntent(16), new DefendIntent(), new BuffIntent())
            ];
            phase3 = [
                Move("SPIN_ACCELERATE", async t =>
                {
                    await Attack(t, 32, gesture: "accelerate");
                    if (!Rising && Creature.IsAlive) await AddStatuses(t.Where(x => x.IsAlive).ToArray(), 3);
                }, new SingleAttackIntent(32), new ShuffleIntent(3, "ACCELERATE")),
                Move("SPIN_WILD", async t =>
                {
                    await Attack(t, 5, 6);
                    if (Rising || Creature.IsDead) return;
                    foreach (var target in t.Where(x => x.IsAlive))
                    {
                        await Give<VulnerablePower>(target, 2);
                        await Give<WeakPower>(target, 2);
                    }
                }, new MultiAttackIntent(5, () => 6), new DebuffIntent()),
                Move("SPIN_HEAVY", async t =>
                {
                    await Attack(t, SpinHeavy, heavy: true);
                    if (Rising || Creature.IsDead) return;
                    foreach (var target in t.Where(x => x.IsAlive))
                        if (target.Player is { } player) await AddCards(player, CardType.Curse, 1);
                }, new SingleAttackIntent(SpinHeavy), new ShuffleIntent(1, "FINISH"))
            ];
            phase4 = [
                Move("DEV_STREAM", async t =>
                {
                    await PpyPresentation.Move(this, "cards");
                    foreach (var target in t.Where(x => x.IsAlive))
                    {
                        if (target.Player is not { } player) continue;
                        await AddCards(player, CardType.Status, 3);
                        await AddCards(player, CardType.Curse, 2);
                    }
                    await Attack(t, 3, 12);
                }, new ShuffleIntent(5, "DEV_STREAM"), new MultiAttackIntent(3, () => 12)),
                Move("DEV_RECOVER", async _ =>
                {
                    PpyPresentation.Cue(this, "restore");
                    await CreatureCmd.Heal(Creature, Math.Ceiling(Creature.MaxHp * 0.15m));
                    await Cleanse();
                    await Grant<ArtifactPower>(6 * CombatState.Players.Count);
                    await Grant<RitualPower>(1);
                }, new HealIntent(), new BuffIntent()),
                Move("DEV_HEAVY", async t =>
                {
                    await Attack(t, 100, heavy: true);
                    if (Rising || Creature.IsDead) return;
                    foreach (var target in t.Where(x => x.IsAlive))
                    {
                        await Give<VulnerablePower>(target, 2);
                        await Give<WeakPower>(target, 2);
                        await Give<FrailPower>(target, 2);
                    }
                }, new SingleAttackIntent(100), new DebuffIntent())
            ];
            timingOpening = phase2[0];
            rankOpening = phase4[0];
        }

        var afterRise = new ConditionalBranchState("NEXT_PHASE");
        afterRise.AddState(timingOpening, () => Phase == 1);
        afterRise.AddState(phase3[0], () => Phase == 2);
        afterRise.AddState(rankOpening, () => Phase == 3);
        _rise = new MoveState("RISE", Rise, new HealIntent(), new BuffIntent())
        {
            MustPerformOnceBeforeTransitioning = true,
            FollowUpState = afterRise
        };

        foreach (var loop in new[] { phase1, phase2, phase3, phase4 })
        {
            for (int i = 0; i < loop.Length; i++)
                loop[i].FollowUpState = loop[(i + 1) % loop.Length];
        }
        List<MonsterState> moves = [..phase1, ..phase2, ..phase3, ..phase4, _rise, afterRise];
        if (!LightBoss) moves.AddRange([timingOpening, rankOpening]);
        return new MonsterMoveStateMachine(moves, phase1[0]);
    }

    private MoveState Move(string id, Func<IReadOnlyList<Creature>, Task> perform, params AbstractIntent[] intents) =>
        new(id, async targets =>
        {
            await perform(targets);
            bool unlock = !PhaseActed;
            PhaseActed = true;
            if (unlock) HiddenBlockHud.Refresh(Creature);
            _forcedTurn = false;
        }, intents);

    internal async Task Fallen(CardModel? source)
    {
        _banPending = false;
        _banAction = null;
        if (Phase >= 3)
        {
            // Keep the same sprite through the last hit, kneel, recovery and exit.
            // Native death normally unlinks the node before AfterDeath runs.
            Rising = true;
            var ending = Banter.Finish(source);
            var state = Creature.CombatState;
            var room = NCombatRoom.Instance;
            var node = Creature.GetCreatureNode();
            try
            {
                node?.AnimHideIntent();
                await PpyPresentation.Move(this, "fall");
                await PpyDialogue.Farewell(this, ending);
                await PpyPresentation.Move(this, "escape");
            }
            finally
            {
                Rising = false;
                if (Godot.GodotObject.IsInstanceValid(room) && Godot.GodotObject.IsInstanceValid(node)
                    && room!.CreatureNodes.Contains(node!))
                {
                    room.RemoveCreatureNode(node!);
                    node!.QueueFree();
                }
                // Match CreatureCmd's removal order, including death during the boss's own move.
                if (state != null && state.Enemies.Contains(Creature) && Creature.CombatState == state)
                {
                    bool acting = IsPerformingMove || Creature.IsAttacking;
                    CombatManager.Instance.RemoveCreature(Creature);
                    if (!acting)
                        state.RemoveCreature(Creature);
                }
            }
            return;
        }
        if (LightBoss && IsSpinning)
        {
            _spinWindow = 0;
            PpyPresentation.Cue(this, "spin_end");
        }
        Rising = true;
        HiddenCombat.InvalidateLayer(Creature);
        SetMoveImmediate(_rise, forceTransition: true);
        await PpyPresentation.Move(this, "fall");
        await RefreshIntent();
    }

    private async Task Rise(IReadOnlyList<Creature> _)
    {
        Phase++;
        PhaseActed = false;
        _banLines = 0;
        _banPending = false;
        _banAction = null;
        _forcedTurn = false;
        _spinWindow = 0;
        SpinBonus = false;
        _thisTurn.Clear();
        _lastTurn = [];
        _replayHits.Clear();
        int levelHp = BaseHealth(Phase, Light);
        decimal multiplayerHp = Creature.ScaleHpForMultiplayer(levelHp, CombatState.Encounter,
            CombatState.Players.Count, CombatState.RunState.CurrentActIndex);
        decimal hp = HardRockCombat.PhaseHealth(multiplayerHp, this);
        await CreatureCmd.SetMaxHp(Creature, hp);
        await CreatureCmd.Heal(Creature, hp);
        // The rise is a separate enemy turn. Keep the stacks, but start their
        // next Strength tick after the first real move of the new phase.
        if (Whitecar && Creature.GetPower<RitualPower>() is { } ritual)
            await ritual.AfterApplied(Creature, null);
        Rising = false;
        if (LightBoss) BanchoDt.ChangedPhase(CombatState);
        await PpyPresentation.Move(this, "rise");
        if (LightBoss) await StartLightPhase();
    }

    private async Task ClearWarmup(IReadOnlyList<Creature> targets)
    {
        await Cleanse();
        if (!Whitecar) return;
        await CreatureCmd.Heal(Creature, Math.Ceiling(Creature.MaxHp * .15m));
        foreach (var target in targets.Where(t => t.IsAlive))
        {
            if (target.GetPower<IntangiblePower>() is { } intangible) await PowerCmd.Remove(intangible);
            await StripBuffs(target, 3);
        }
    }

    private async Task RankHeavy(IReadOnlyList<Creature> targets)
    {
        await Attack(targets, HeavyBase, heavy: true);
        if (Whitecar)
            foreach (var target in targets.Where(t => t.IsAlive))
                await StripBuffs(target, 2);
    }

    // IsVisible depends on the local player. Use the model's own visibility flag
    // so every peer rolls from the same list, including in mixed parties.
    private static readonly Func<PowerModel, bool> VisibleBuff =
        AccessTools.PropertyGetter(typeof(PowerModel), "IsVisibleInternal").CreateDelegate<Func<PowerModel, bool>>();

    private async Task StripBuffs(Creature target, int count)
    {
        var context = new ThrowingPlayerChoiceContext();
        for (int i = 0; i < count && target.IsAlive; i++)
        {
            var choices = target.Powers.Where(p => p is not (BpmPower or ComboPower)
                && p.TypeForCurrentAmount == PowerType.Buff && VisibleBuff(p)).ToArray();
            if (choices.Length == 0) return;
            var power = choices[RunRng.MonsterAi.NextInt(choices.Length)];
            if (power.StackType != PowerStackType.Counter || power.Amount <= 1)
            {
                await PowerCmd.Remove(power);
                continue;
            }

            // Remove an existing layer directly. Applying negative Strength as a
            // new power would spend Artifact instead of removing that layer.
            power.SetAmount(power.Amount - 1);
            await Hook.AfterPowerAmountChanged(CombatState, context, power, -1, null, null);
        }
    }

    private Task FinishBuff() => Whitecar ? Grant<RitualPower>(4) : Grant<StrengthPower>(Light ? 1 : 2);

    private Task RankBuff(int strength) => Whitecar ? Grant<RitualPower>(2) : Grant<StrengthPower>(strength);

    private async Task RankShield(IReadOnlyList<Creature> targets)
    {
        if (Whitecar)
        {
            await Grant<IntangiblePower>(1);
            if (Creature.GetPower<IntangiblePower>() is { } power) power.SkipNextDurationTick = true;
        }
        await Block(Whitecar ? 100 : Light ? 38 : 70);
    }

    private async Task Calibrate(IReadOnlyList<Creature> targets)
    {
        await PpyPresentation.Move(this, "buff");
        if (!Whitecar)
        {
            await Block(Light ? 30 : 48);
            return;
        }
        foreach (var target in targets)
        {
            for (int i = 0; i < StatDrains; i++)
            {
                await Give<StrengthPower>(target, -1);
                await Give<DexterityPower>(target, -1);
            }
            await Give<WeakPower>(target, 5);
            await Give<VulnerablePower>(target, 5);
            await Give<PoisonPower>(target, 5);
            await Give<DoomPower>(target, 5);
            await Give<FrailPower>(target, 5);
        }
        await Grant<StrengthPower>(CalibrateStrength);
        await Block(1000);
    }

    private async Task StartBan()
    {
        BanActive = true;
        _banLines = PippiChallengeSchedule.CrossedLines(Creature.CurrentHp, Creature.MaxHp, Whitecar);
        await Grant<PpyBanPower>(1);
    }

    private async Task TapSetup(IReadOnlyList<Creature> targets, bool opening)
    {
        if (!Whitecar)
        {
            await Block(Light ? 28 : 50);
            return;
        }
        await PpyPresentation.Move(this, opening ? "timing" : "drain_energy");
        if (opening)
        {
            await Grant<PpyTimingPower>(1);
            if (!BanActive) await StartBan();
        }
        foreach (var target in targets)
            await Give<PpyDrainEnergyPower>(Whitecar ? 2 : 1, target);
    }

    private sealed class EchoIntent(AttackRecord recording) : SingleAttackIntent(0)
    {
        public override int Repeats => recording.Hits.Length;
        public override int GetTotalDamage(IEnumerable<Creature> targets, Creature owner) => recording.Hits.Sum();
        public override LocString GetIntentLabel(IEnumerable<Creature> targets, Creature owner)
        {
            var loc = new LocString("intents", "PIPPI-REPLAY.label");
            loc.Add("Hits", recording.Label);
            return loc;
        }
        protected override LocString GetIntentDescription(IEnumerable<Creature> targets, Creature owner)
        {
            var loc = new LocString("intents", "PIPPI-REPLAY.description");
            loc.Add("Card", recording.Card.Title);
            loc.Add("Hits", recording.Label);
            return loc;
        }
    }

    private async Task PlayReplay(IReadOnlyList<Creature> targets)
    {
        SetIntents(NextMove, [new StunIntent()]);
        if (_lastTurn.Length == 0)
        {
            await PpyPresentation.Move(this, "empty");
            return;
        }
        var recording = _lastTurn[^1];
        await PpyPresentation.Replay(this, recording.Card, recording.Hits.Length);
        var guard = await BanchoAbort.Guard(Creature, targets,
            recording.Hits.Select(hit => (decimal)hit), ValueProp.Unpowered);
        InSeries=recording.Hits.Length>1;
        try
        {
            for (int i = 0; i < recording.Hits.Length; i++)
            {
                PpyPresentation.Beat(this, i, recording.Hits.Length);
                await CreatureCmd.Damage(new ThrowingPlayerChoiceContext(), targets.Where(t => t.IsAlive).ToArray(),
                    recording.Hits[i], ValueProp.Unpowered, Creature, null, null);
            }
        }
        finally
        {
            foreach (var gift in guard) gift.Release();
            InSeries=false;
            PpyPresentation.ReleaseStrike(this);
        }
    }

    private void FinishBannedTurn(GameAction action)
    {
        if (!_banPending || (_banAction != null && _banAction != action) || CombatState.CurrentSide != CombatSide.Player || Creature.IsDead ||
            !CombatManager.Instance.IsInProgress)
            return;
        _banPending = false;
        _banAction = null;
        _forcedTurn = true;
        Banter.Banned();
        PpyPresentation.Cue(this, "ban");
        _ = RefreshIntent();
        foreach (var player in CombatState.Players.Where(p => p.Creature.IsAlive))
            CombatManager.Instance.SetReadyToEndTurn(player, canBackOut: false);
    }

    private async Task StartLightPhase()
    {
        switch (Phase)
        {
            case 1:
                await Grant<PpyRewindPower>(1);
                PpyPresentation.Cue(this, "deck_rewind");
                break;
            case 2:
                _spinWindow = 1;
                _spinDegrees = 0;
                await Grant<PpySpinnerPower>(1);
                PpyPresentation.Cue(this, "spin_light");
                await PpyPresentation.Move(this, "spin");
                foreach (var target in CombatState.PlayerCreatures.Where(t => t.IsAlive))
                {
                    await Give<WeakPower>(target, 2);
                    await Give<FrailPower>(target, 2);
                }
                break;
            case 3:
                _spinDegrees = 0;
                foreach (var tape in _tapes.Values) tape.Plays = 0;
                await Grant<PpyDeveloperPower>(1);
                break;
        }
    }

    internal async Task RotateDeveloper(int turn)
    {
        if (turn <= 1 || Rising || !Creature.IsAlive) return;
        if (Creature.GetPower<PpyReadingPower>() is { } read) await PowerCmd.Remove(read);
        if (Creature.GetPower<PpyRewindPower>() is { } rewind) await PowerCmd.Remove(rewind);
        if (Creature.GetPower<PpySpinnerPower>() is { } spin)
        {
            _spinWindow = 0;
            PpyPresentation.Cue(this, "spin_end");
            await PowerCmd.Remove(spin);
        }
        switch ((turn - 2) % 3)
        {
            case 0:
                await Grant<PpyReadingPower>(1);
                PpyPresentation.Cue(this, "deck_read");
                break;
            case 1:
                await Grant<PpyRewindPower>(1);
                var me = MegaCrit.Sts2.Core.Context.LocalContext.GetMe(CombatState);
                PpyPresentation.Cue(this, "deck_rewind", me == null ? 0 : Progress(me));
                break;
            case 2:
                _spinWindow = 1;
                await Grant<PpySpinnerPower>(1);
                PpyPresentation.Cue(this, "spin_resume", SpinDegrees);
                break;
        }
    }

    private static int MeterFloor(Creature target) =>
        target.HasPower<FreedomDivePower>() ? FreedomDivePower.Floor : BpmPower.StartingBpm;

    // Use the model's visibility, never the local HUD. The same stream and
    // stable ordering must select the same effect on every client.
    private async Task StepLightSpinner()
    {
        // Both the third bar and Developer count the living party on each hit.
        // Deaths and revivals only affect the next step, never past progress.
        int players = CombatState.Players.Count(p => p.Creature.IsAlive);
        int before = SpinDegrees / 360;
        _spinDegrees += 360m / HitsPerLap(players);
        int degrees = SpinDegrees;
        PpyPresentation.Cue(this, "spin_step", degrees);
        int laps = degrees / 360;
        if (laps == before) return;
        PpyPresentation.Cue(this, "spin_tick", laps);
        Creature.GetPower<PpySpinnerPower>()?.CompleteLap();
        foreach (var player in CombatState.Players)
        {
            var target = player.Creature;
            if (target.IsDead || BanchoBan.Blocks(player, 3)) continue;
            var fight = PippiFight.For(target);
            var choices = target.Powers.Where(p => VisibleBuff(p) && p switch
            {
                ComboPower => fight is { Combo: > 0 },
                BpmPower => p.Amount > MeterFloor(target),
                _ => p.TypeForCurrentAmount is PowerType.Buff or PowerType.Debuff
            }).OrderBy(p => p.Id.Entry, StringComparer.Ordinal).ToArray();
            if (choices.Length == 0) continue;
            var power = choices[RunRng.MonsterAi.NextInt(choices.Length)];
            PpyPresentation.Lift(this, power, true);
            switch (power)
            {
                case ComboPower combo when fight != null:
                    int old = fight.Combo;
                    fight.Combo = 0;
                    combo.NotifyComboChanged(-old);
                    PippiFight.RefreshHandCosts(player);
                    break;
                case BpmPower bpm:
                    await PowerCmd.ModifyAmount(new ThrowingPlayerChoiceContext(), bpm, MeterFloor(target) - bpm.Amount, Creature, null);
                    break;
                default:
                    await PowerCmd.Remove(power);
                    break;
            }
        }
    }

    private async Task SpinStart(IReadOnlyList<Creature> targets)
    {
        _spinDamage = 0;
        _spinWindow = 1;
        await Grant<PpySpinnerPower>(1);
        await PpyPresentation.Move(this, "spin");
        foreach (var target in targets)
        {
            if (target.Player is not { } player) continue;
            await AddCards(player, CardType.Curse, Whitecar ? 2 : 1);
            await AddCards(player, CardType.Status, Whitecar ? 4 : 3);
        }
    }

    private async Task SpinAccelerate(IReadOnlyList<Creature> targets)
    {
        PpyPresentation.Cue(this, "spin_bank", SpinCircles);
        _spinWindow = 2;
        SetIntents(_spinFinish, SpinIntents());
        await Attack(targets, AccelerateDamage, gesture: "accelerate");
        if (Whitecar) await Grant<RitualPower>(25);
    }

    private AbstractIntent[] SpinIntents() => SpinCircles switch
    {
        4 => [new StunIntent()],
        3 => [new SingleAttackIntent(Light ? 34 : 60)],
        _ => [new SingleAttackIntent(Light ? 34 : 60), new HealIntent()]
    };

    private async Task FinishSpin(IReadOnlyList<Creature> targets)
    {
        int circles = SpinCircles;
        _spinWindow = 0;
        PpyPresentation.Cue(this, "spin_end");
        if (Creature.HasPower<PpySpinnerPower>()) await PowerCmd.Remove<PpySpinnerPower>(Creature);
        if (circles == 4)
        {
            SpinBonus = true;
            await Grant<PpySpinBonusPower>(1);
            await PpyPresentation.Move(this, "spin_bonus");
            return;
        }

        await Attack(targets, Light ? 34 : 60, gesture: "cash_out");
        if (circles < 3)
        {
            PpyPresentation.Cue(this, "restore");
            await CreatureCmd.Heal(Creature, Math.Ceiling(Creature.MaxHp * (3 - circles) * (Light ? 0.03m : 0.04m)));
        }
    }

    private async Task OpenRanking(IReadOnlyList<Creature> _)
    {
        RankingActive = true;
        await PpyPresentation.Move(this, "shell");
        await Grant<PpyRankingPower>(1);
        await RankBuff(2);
        await RankLeaders(_);
    }

    private async Task RankStream(IReadOnlyList<Creature> targets)
    {
        await Attack(targets, RankDamage, RankHits);
        if (Whitecar)
        {
            foreach (var target in targets.Where(t => t.IsAlive))
            {
                if (target.GetPower<ArtifactPower>() is { } artifact) await PowerCmd.Remove(artifact);
                await Give<VulnerablePower>(target, 6, fracture: true);
            }
            return;
        }
    }

    private async Task Unban(IReadOnlyList<Creature> targets)
    {
        await PpyPresentation.Move(this, "unban");
        await RankLeaders(targets);
    }

    private async Task RankLeaders(IReadOnlyList<Creature> targets)
    {
        foreach (var target in targets)
        {
            if (target.Player is not { } player || !_scores.TryGetValue(player, out var board) || board.Count == 0)
                continue;
            var card = board.OrderByDescending(entry => entry.Value).ThenBy(entry => entry.Key.Entry, StringComparer.Ordinal).First().Key;
            await Give<PpyScorePenaltyPower>(target, 1);
            if (target.GetPower<PpyScorePenaltyPower>() is { } penalty)
            {
                penalty.Mark(card);
                PpyPresentation.Penalize(this, player, card);
            }
        }
    }

    private async Task Transfer(IReadOnlyList<Creature> targets)
    {
        int weak = Creature.GetPowerAmount<WeakPower>();
        int vulnerable = Creature.GetPowerAmount<VulnerablePower>();
        await Cleanse("transfer");
        foreach (var target in targets)
        {
            if (weak > 0) await Give<WeakPower>(target, weak);
            if (vulnerable > 0) await Give<VulnerablePower>(target, vulnerable);
        }
    }

    private async Task Cleanse(string gesture = "clear")
    {
        await PpyPresentation.Move(this, gesture);
        foreach (var power in Creature.Powers.Where(p => p.TypeForCurrentAmount == PowerType.Debuff).ToArray())
            await PowerCmd.Remove(power);
    }

    private sealed class ShuffleIntent(int count, string key) : StatusIntent(count)
    {
        protected override LocString GetIntentDescription(IEnumerable<Creature> targets, Creature owner) =>
            new("events", "PIPPI_PPY.INTENT." + key);
    }

    private async Task AddStatuses(IReadOnlyList<Creature> targets, int count)
    {
        await PpyPresentation.Move(this, "cards");
        foreach (var target in targets)
        {
            if (target.Player is not { } player) continue;
            await AddCards(player, CardType.Status, count);
        }
    }

    private async Task AddCards(Player player, CardType type, int count, PileType pile = PileType.Draw)
    {
        var source = type == CardType.Curse ? (CardPoolModel)ModelDb.CardPool<CurseCardPool>() : ModelDb.CardPool<StatusCardPool>();
        var pool = source.AllCards.Where(card => card.Type == type && card.CanBeGeneratedInCombat &&
            (type != CardType.Curse || card.CanBeGeneratedByModifiers)).ToArray();
        if (pool.Length == 0) return;
        for (int i = 0; i < count; i++)
        {
            var card = CombatState.CreateCard(pool[RunRng.MonsterAi.NextInt(pool.Length)], player);
            PpyPresentation.Send(this, player.Creature, type == CardType.Curse ? "curse" : "status", i);
            await CardPileCmd.AddGeneratedCardToCombat(card, pile, player,
                pile == PileType.Draw ? CardPilePosition.Random : CardPilePosition.Bottom);
        }
    }

    internal void CapturePlay(CardPlay play)
    {
        if (!LightBoss && Phase == 1 && play.Card.Type == CardType.Attack)
            _replayHits[play.Card] = [];
    }

    internal void RecordPlay(CardPlay play)
    {
        if (LightBoss || Phase != 1 || !_replayHits.Remove(play.Card, out var hits) || hits.Count == 0) return;
        var record = new AttackRecord(play.Card, hits.ToArray());
        _thisTurn.Add(record);
        if (NextMove.Id == "REPLAY" || (!Whitecar && NextMove.Id == "TIMING_OPEN"))
        {
            SetIntents(NextMove, [new EchoIntent(record)]);
            _ = RefreshIntent();
        }
    }

    internal async Task RecordHit(DamageResult result, CardModel? source, Creature? dealer)
    {
        if (result.TotalDamage > 0 && CombatState.CurrentSide == CombatSide.Player)
            PpyPresentation.React(this, result.WasFullyBlocked);
        if (Phase == 1 && result.TotalDamage > 0 && source != null && _replayHits.TryGetValue(source, out var hits))
            hits.Add(Math.Max(1, (int)result.TotalDamage / (Whitecar ? 5 : 10)));

        long lost = Math.Max(0, result.UnblockedDamage);
        if (lost == 0) return;
        if (LightBoss)
        {
            if (IsSpinning && !Rising && Creature.IsAlive && Creature.HasPower<PpySpinnerPower>())
                await StepLightSpinner();
            return;
        }
        if (BanActive && Creature.IsAlive)
        {
            int lines = PippiChallengeSchedule.CrossedLines(Creature.CurrentHp, Creature.MaxHp, Whitecar);
            if ((lines & ~_banLines) != 0 && CombatState.CurrentSide == CombatSide.Player)
            {
                if (!_banPending) _banAction = _executor?.CurrentlyRunningAction;
                _banPending = true;
            }
            _banLines |= lines;
        }

        if (_spinWindow != 0 && Phase == 2 && SpinCircles < 4)
        {
            int before = SpinCircles;
            _spinDamage += lost;
            if (SpinCircles == 4 && Creature.GetPower<PpySpinnerPower>() is { } spin) await PowerCmd.Remove(spin);
            else Creature.GetPower<PpySpinnerPower>()?.Refresh();
            if (before != SpinCircles)
            {
                PpyPresentation.Cue(this, "spin_tick", SpinCircles);
                if (NextMove == _spinFinish)
                {
                    SetIntents(_spinFinish, SpinIntents());
                    await RefreshIntent();
                }
            }
        }

        if (source is { Type: CardType.Attack } && dealer?.Player is { } player)
        {
            if (!_scores.TryGetValue(player, out var board))
                _scores[player] = board = [];
            board[source.Id] = board.GetValueOrDefault(source.Id) + lost;
        }
    }

    internal async Task EnemyTurn()
    {
        _banPending = false;
        _banAction = null;
        _lastTurn = _thisTurn.ToArray();
        _thisTurn.Clear();
        if (SpinBonus)
        {
            SpinBonus = false;
            await PowerCmd.Remove<PpySpinBonusPower>(Creature);
        }
    }

    internal Task RefreshIntent() => Creature.GetCreatureNode()?.UpdateIntent(CombatState.Players.Select(p => p.Creature)) ??
        Task.CompletedTask;

    // These are independent DT/NC actions. Keeping them out of the normal state
    // machine prevents both advancing the six moves and rolling the heavy hit.
    internal PippiTempoCombat.BonusMove? FinalBonus(int roll)
    {
        if (!Whitecar || Phase != 3 || Rising || _forcedTurn) return null;
        static PippiTempoCombat.BonusMove Bonus(string key, Func<IReadOnlyList<Creature>, Task> action, AbstractIntent intent)
            => new(new MoveState(key, action, intent), new([intent], action));
        return roll switch
        {
            0 => Bonus("EXTRA_BOOST", async _ =>
            {
                await PpyPresentation.Move(this, "boost");
                await Grant<ArtifactPower>(10);
                await Grant<StrengthPower>(10);
            }, new BuffIntent()),
            1 => Bonus("EXTRA_STREAM", targets => Attack(targets, 2, 10), new MultiAttackIntent(2, () => 10)),
            2 => Bonus("EXTRA_CHAINS", async targets =>
            {
                await PpyPresentation.Move(this, "transfer");
                foreach (var target in targets.Where(t => t.IsAlive))
                    await Give<ChainsOfBindingPower>(target, 1);
            }, new DebuffIntent()),
            3 => Bonus("EXTRA_CURSES", async targets =>
            {
                await PpyPresentation.Move(this, "cards");
                foreach (var target in targets.Where(t => t.IsAlive))
                {
                    if (target.Player is not { } player) continue;
                    await AddCards(player, CardType.Curse, 1, PileType.Hand);
                    await AddCards(player, CardType.Curse, 1);
                    await AddCards(player, CardType.Curse, 1, PileType.Discard);
                }
            }, new ShuffleIntent(3, "CURSES")),
            4 => Bonus("EXTRA_STATUS", targets => AddStatuses(targets.Where(t => t.IsAlive).ToArray(), 5), new StatusIntent(5)),
            _ => throw new ArgumentOutOfRangeException(nameof(roll))
        };
    }

    internal PippiTempoCombat.AdaptedMove? TempoMove(MoveState native, MoveState candidate)
    {
        if (Rising || _forcedTurn || native == _rise || (Phase == 3 && Whitecar))
            return null;
        (decimal damage, int hits) = (Phase, candidate.Id) switch
        {
            (0, "WARMUP") => (OpeningDamage, 1),
            (0, "WARMUP_FINISH") => (FinishDamage, 1),
            (1, "TIMING_STREAM") => (TimingDamage, TimingHits),
            (1, "TIMING_HEAVY") => (TimingHeavy, 1),
            (1, "ENERGY_DOWN") when LightBoss => (16, 1),
            (2, "SPIN_ACCELERATE") when LightBoss => (32, 1),
            (2, "SPIN_WILD") => (5, 6),
            (3, "DEV_STREAM") => (3, 12),
            (3, "DEV_HEAVY") => (100, 1),
            (2, "SPIN_HEAVY") => (SpinHeavy, 1),
            (3, "RANK_STREAM") => (RankDamage, RankHits),
            (3, "RANK_HEAVY") => (HeavyBase, 1),
            _ => (0m, 0)
        };
        if (hits == 0)
            return null;
        return new(candidate.Intents.OfType<AttackIntent>().ToArray(), targets => Attack(targets, candidate.Id == "RANK_HEAVY" ? HeavyBase : damage, hits, heavy: candidate.Id is "TIMING_HEAVY" or "SPIN_HEAVY" or "RANK_HEAVY" or "DEV_HEAVY"));
    }

    internal bool InSeries {get;private set;}

    private async Task Attack(IReadOnlyList<Creature> _, decimal amount, int hits = 1, bool heavy = false,
        string? gesture = null)
    {
        string motion = gesture ?? (heavy ? Phase switch { 2 => "orbit", 3 => "collapse", _ => "drop" }
            : hits > 1 ? "stream" : "strike");
        bool custom = PpyPresentation.HasStage(this);
        await PpyPresentation.Move(this, motion, hits);
        var guard = await BanchoAbort.Guard(Creature, CombatState.PlayerCreatures,
            Enumerable.Repeat(amount, hits), ValueProp.Move);
        Banter.Heavy = heavy;
        InSeries=hits>1;
        try
        {
            // The native command calls BeforeDamage once per hit, even in a party.
            // PpyLifePower sends each receiver its impact on that same damage pass.
            int index = 0;
            var attack = DamageCmd.Attack(amount).FromMonster(this).WithHitCount(hits).WithNoAttackerAnim();
            if (custom)
                attack.BeforeDamage(() =>
                {
                    PpyPresentation.Beat(this, index++, hits);
                    return Task.CompletedTask;
                });
            else
                attack.WithHitFx("vfx/vfx_attack_slash");
            await attack.Execute(null);
        }
        finally
        {
            foreach (var gift in guard) gift.Release();
            Banter.Heavy = false;
            InSeries=false;
            PpyPresentation.ReleaseStrike(this);
        }
    }

    private async Task Block(int amount)
    {
        await PpyPresentation.Move(this, "block");
        // The native multiplayer model scales enemy move Block once. Keep solo
        // and the other rulesets on their original unpowered path.
        var props = LightBoss && CombatState.Players.Count > 1 ? ValueProp.Move : ValueProp.Unpowered;
        await CreatureCmd.GainBlock(Creature, BanchoCombat.HasKick(CombatState) ? (amount + 1) / 2 : amount, props, null);
    }

    private Task Grant<T>(int amount) where T : PowerModel => Give<T>(Creature, amount);
    private Task Give<T>(int amount, Creature target) where T : PowerModel => Give<T>(target, amount);
    private async Task Give<T>(Creature target, int amount, bool fracture = false) where T : PowerModel
    {
        var applied = await PowerCmd.Apply<T>(new ThrowingPlayerChoiceContext(), target, amount, Creature, null);
        if (applied == null) return;
        if (target == Creature)
        {
            if (applied is HardenedShellPower shell) PpyPresentation.WatchShell(this, shell);
            else if (applied is VigorPower) PpyPresentation.Cue(this, "vigor");
            else if (applied is ArtifactPower) PpyPresentation.Cue(this, "artifact");
            else if (applied is StrengthPower or RitualPower) PpyPresentation.Cue(this, "strength");
            return;
        }
        string? effect = applied switch
        {
            WeakPower => "weak",
            VulnerablePower => fracture ? "fracture" : "vulnerable",
            FrailPower => "frail",
            StrengthPower or DexterityPower when amount < 0 => "weaken",
            PpyDrainEnergyPower => "energy",
            _ => null
        };
        if (effect != null)
            PpyPresentation.Send(this, target, effect);
    }

    private sealed record AttackRecord(CardModel Card, int[] Hits)
    {
        internal string Label => Hits.Length == 1 ? Hits[0].ToString() :
            Hits.All(h => h == Hits[0]) ? $"{Hits[0]}×{Hits.Length}" : $"{Hits.Sum()} ({Hits.Length})";
    }

    [HarmonyPatch(typeof(Hook), nameof(Hook.ShouldTakeExtraTurn))]
    private static class ResolveForcedTurnBeforeExtraPlayerTurns
    {
        private static bool Prefix(ICombatState combatState, ref AbstractModel? source, ref bool __result)
        {
            if (!combatState.Enemies.Any(enemy => enemy.Monster is Ppy { ForcedTurn: true }))
                return true;
            source = null;
            __result = false;
            return false;
        }
    }
}
