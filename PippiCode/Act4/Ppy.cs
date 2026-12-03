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

namespace Pippi.PippiCode.Act4;

public sealed class Ppy : CustomMonsterModel
{
    private static readonly Action<MoveState, IReadOnlyList<AbstractIntent>> SetIntents =
        AccessTools.PropertySetter(typeof(MoveState), nameof(MoveState.Intents))
            .CreateDelegate<Action<MoveState, IReadOnlyList<AbstractIntent>>>();
    private ActionExecutor? _executor;
    private MoveState _rise = null!;
    private MoveState _spinFinish = null!;
    private Dictionary<Player, Dictionary<ModelId, long>> _scores = [];
    private Dictionary<CardModel, List<int>> _replayHits = [];
    private List<AttackRecord> _thisTurn = [];
    private AttackRecord[] _lastTurn = [];
    private int _banLines;
    private bool _banPending;
    private bool _forcedTurn;
    private int _spinWindow;
    private int _spinBank;
    private long _spinDamage;

    internal int Phase { get; private set; }
    internal bool PhaseActed { get; private set; }
    internal bool Rising { get; private set; }
    internal bool BanActive { get; private set; }
    internal bool RankingActive { get; private set; }
    internal bool SpinBonus { get; private set; }
    internal bool IsSpinning => _spinWindow != 0;
    internal bool ForcedTurn => _forcedTurn;
    internal int SpinCircles => _spinBank + Math.Min(2, (int)(_spinDamage / SpinUnit));
    internal bool Light => LightMode.Current;
    private int SpinUnit => Math.Max(1, (int)Math.Ceiling(Creature.MaxHp * (Light ? 0.12m : 0.15m)));
    private decimal HeavyBase => Math.Max(0, Creature.GetPowerAmount<StrengthPower>() * (Light ? 9m : 6m));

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
        _scores = [];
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
        await Grant<PpyLifePower>(1);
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
            Move("WARMUP", async targets => { await Attack(targets, Light ? 18 : 32); await Grant<ArtifactPower>(Light ? 6 : 24); },
                new SingleAttackIntent(Light ? 18 : 32), new BuffIntent()),
            Move("CALIBRATE", Calibrate, new DebuffIntent(), new BuffIntent(), new DefendIntent()),
            Move("WARMUP_STREAM", targets => Attack(targets, 1, Light ? 10 : 12), new MultiAttackIntent(1, () => Light ? 10 : 12)),
            Move("CLEAR_WARMUP", _ => Cleanse(), new BuffIntent()),
            Move("WARMUP_FINISH", async targets => { await Attack(targets, Light ? 12 : 20, gesture: "drive"); await Grant<StrengthPower>(Light ? 1 : 2); },
                new SingleAttackIntent(Light ? 12 : 20), new BuffIntent())
        };
        var phase2 = new[]
        {
            Move("ENERGY_DOWN", targets => TapSetup(targets, false), new DebuffIntent()),
            Move("TIMING_STREAM", targets => Attack(targets, Light ? 3 : 4, 12), new MultiAttackIntent(Light ? 3 : 4, () => 12)),
            Move("REPLAY", PlayReplay, new UnknownIntent()),
            Move("TIMING_HEAVY", targets => Attack(targets, Light ? 50 : 80, heavy: true), new SingleAttackIntent(Light ? 50 : 80)),
            Move("TIMING_STATUS", targets => AddStatuses(targets, 5), new StatusIntent(5))
        };
        var timingOpening = Move("TIMING_OPEN", targets => TapSetup(targets, true), new BuffIntent(), new DebuffIntent());
        timingOpening.FollowUpState = phase2[1];

        _spinFinish = Move("SPIN_FINISH", FinishSpin, new SingleAttackIntent(Light ? 34 : 60), new HealIntent());
        var phase3 = new[]
        {
            Move("SPIN_OPEN", SpinStart, new BuffIntent(), new StatusIntent(4)),
            Move("SPIN_ACCELERATE", SpinAccelerate, new SingleAttackIntent(Light ? 38 : 70)),
            _spinFinish,
            Move("SPIN_HEAVY", targets => Attack(targets, Light ? 58 : 100, heavy: true), new SingleAttackIntent(Light ? 58 : 100))
        };
        var phase4 = new[]
        {
            Move("RANK_REPEAT", async _ => { await PpyPresentation.Move(this, "boost"); await Grant<StrengthPower>(2); }, new BuffIntent()),
            Move("RANK_STREAM", RankStream, new MultiAttackIntent(Light ? 6 : 4, () => Light ? 8 : 12), new DebuffIntent()),
            Move("UNBAN", Unban, new DebuffIntent()),
            Move("RANK_HEAVY", targets => Attack(targets, HeavyBase, heavy: true), new SingleAttackIntent(() => HeavyBase)),
            Move("RANK_CLEANSE", Transfer, new DebuffIntent(), new BuffIntent()),
            Move("RANK_SHIELD", _ => Block(Creature.MaxHp), new DefendIntent())
        };
        var rankOpening = Move("RANK_OPEN", OpenRanking, new BuffIntent());
        rankOpening.FollowUpState = phase4[1];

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
        List<MonsterState> moves = [..phase1, ..phase2, ..phase3, ..phase4, timingOpening, rankOpening, _rise, afterRise];
        return new MonsterMoveStateMachine(moves, phase1[0]);
    }

    private MoveState Move(string id, Func<IReadOnlyList<Creature>, Task> perform, params AbstractIntent[] intents) =>
        new(id, async targets =>
        {
            await perform(targets);
            PhaseActed = true;
            _forcedTurn = false;
        }, intents);

    internal async Task Fallen()
    {
        _banPending = false;
        if (Phase >= 3)
        {
            // Keep the same sprite through the last hit, kneel, recovery and exit.
            // Native death normally unlinks the node before AfterDeath runs.
            Rising = true;
            var state = Creature.CombatState;
            var room = NCombatRoom.Instance;
            var node = Creature.GetCreatureNode();
            try
            {
                node?.AnimHideIntent();
                await PpyPresentation.Move(this, "fall");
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
        BanActive = false;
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
        Rising = false;
        await PpyPresentation.Move(this, "rise");
    }

    private async Task Calibrate(IReadOnlyList<Creature> targets)
    {
        await PpyPresentation.Move(this, "buff");
        foreach (var target in targets)
        {
            await Give<WeakPower>(target, 3);
            await Give<VulnerablePower>(target, 3);
            await Give<FrailPower>(target, 3);
            await Give<StrengthPower>(target, Light ? -1 : -3);
            await Give<DexterityPower>(target, Light ? -1 : -3);
        }
        await Grant<VigorPower>(Light ? 4 : 8);
        await Block(Light ? 180 : 500);
    }

    private async Task TapSetup(IReadOnlyList<Creature> targets, bool opening)
    {
        await PpyPresentation.Move(this, opening ? "timing" : "drain_energy");
        if (opening)
        {
            BanActive = true;
            await Grant<PpyTimingPower>(1);
            await Grant<PpyBanPower>(1);
        }
        foreach (var target in targets)
            await Give<PpyDrainEnergyPower>(1, target);
    }

    private async Task PlayReplay(IReadOnlyList<Creature> targets)
    {
        if (_lastTurn.Length == 0)
        {
            await PpyPresentation.Move(this, "empty");
            return;
        }
        var recording = _lastTurn[RunRng.MonsterAi.NextInt(_lastTurn.Length)];
        await PpyPresentation.Replay(this, recording.Card);
        try
        {
            for (int i = 0; i < recording.Hits.Length; i++)
            {
                PpyPresentation.Beat(this, i, recording.Hits.Length);
                await CreatureCmd.Damage(new ThrowingPlayerChoiceContext(), targets.Where(t => t.IsAlive).ToArray(),
                    recording.Hits[i] / 10, ValueProp.Unpowered, Creature, null, null);
            }
        }
        finally
        {
            PpyPresentation.ReleaseStrike(this);
        }
    }

    private void FinishBannedTurn(GameAction action)
    {
        if (!_banPending || CombatState.CurrentSide != CombatSide.Player || Creature.IsDead ||
            !CombatManager.Instance.IsInProgress)
            return;
        _banPending = false;
        _forcedTurn = true;
        PpyPresentation.Cue(this, "ban");
        foreach (var player in CombatState.Players.Where(p => p.Creature.IsAlive))
            CombatManager.Instance.SetReadyToEndTurn(player, canBackOut: false);
    }

    private async Task SpinStart(IReadOnlyList<Creature> targets)
    {
        _spinBank = 0;
        _spinDamage = 0;
        _spinWindow = 1;
        await Grant<PpySpinnerPower>(1);
        await PpyPresentation.Move(this, "spin");
        foreach (var target in targets)
        {
            if (target.Player is not { } player) continue;
            await AddCards(player, CardType.Curse, 1);
            await AddCards(player, CardType.Status, 3);
        }
    }

    private async Task SpinAccelerate(IReadOnlyList<Creature> targets)
    {
        _spinBank = SpinCircles;
        PpyPresentation.Cue(this, "spin_bank");
        _spinDamage = 0;
        _spinWindow = 2;
        SetIntents(_spinFinish, SpinIntents());
        await Attack(targets, Light ? 38 : 70, gesture: "accelerate");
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
        await PowerCmd.Remove<PpySpinnerPower>(Creature);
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
        int shell = Math.Max(1, (int)Math.Ceiling(Creature.MaxHp * 0.2m));
        await Grant<HardenedShellPower>(shell * (BanchoCombat.HasKick(CombatState) ? 2 : 1));
        await Grant<PpyRankingPower>(1);
        await Grant<PpyComboDrainPower>(Light ? 50 : 100);
        await Grant<StrengthPower>(2);
    }

    private async Task RankStream(IReadOnlyList<Creature> targets)
    {
        await Attack(targets, Light ? 6 : 4, Light ? 8 : 12);
        for (int hit = 0; hit < 6; hit++)
        {
            foreach (var target in targets.Where(t => t.IsAlive))
                await Give<VulnerablePower>(target, 1, fracture: true);
        }
    }

    private async Task Unban(IReadOnlyList<Creature> targets)
    {
        await PpyPresentation.Move(this, "unban");
        foreach (var target in targets)
        {
            if (target.Player is not { } player || !_scores.TryGetValue(player, out var board) || board.Count == 0)
                continue;
            var card = board.OrderByDescending(entry => entry.Value).ThenBy(entry => entry.Key.Entry, StringComparer.Ordinal).First().Key;
            await Give<PpyScorePenaltyPower>(target, 1);
            if (target.GetPower<PpyScorePenaltyPower>() is { } penalty)
            {
                penalty.Mark(card, Light);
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

    private async Task AddStatuses(IReadOnlyList<Creature> targets, int count)
    {
        await PpyPresentation.Move(this, "cards");
        foreach (var target in targets)
        {
            if (target.Player is not { } player) continue;
            await AddCards(player, CardType.Status, count);
        }
    }

    private async Task AddCards(Player player, CardType type, int count)
    {
        var source = type == CardType.Curse ? (CardPoolModel)ModelDb.CardPool<CurseCardPool>() : ModelDb.CardPool<StatusCardPool>();
        var pool = source.AllCards.Where(card => card.Type == type && card.CanBeGeneratedInCombat &&
            (type != CardType.Curse || card.CanBeGeneratedByModifiers)).ToArray();
        if (pool.Length == 0) return;
        for (int i = 0; i < count; i++)
        {
            var card = CombatState.CreateCard(pool[RunRng.MonsterAi.NextInt(pool.Length)], player);
            PpyPresentation.Send(this, player.Creature, type == CardType.Curse ? "curse" : "status", i);
            await CardPileCmd.AddGeneratedCardToCombat(card, PileType.Draw, player, CardPilePosition.Random);
        }
    }

    internal void CapturePlay(CardPlay play)
    {
        if (Phase == 1 && play.Card.Type == CardType.Attack)
            _replayHits[play.Card] = [];
    }

    internal void RecordPlay(CardPlay play)
    {
        if (Phase == 1 && _replayHits.Remove(play.Card, out var hits))
            _thisTurn.Add(new AttackRecord(play.Card, [..hits]));
    }

    internal async Task RecordHit(DamageResult result, CardModel? source, Creature? dealer)
    {
        if (result.TotalDamage > 0 && CombatState.CurrentSide == CombatSide.Player)
            PpyPresentation.React(this, result.WasFullyBlocked);
        if (Phase == 1 && source != null && _replayHits.TryGetValue(source, out var hits))
            hits.Add(result.BlockedDamage + result.IntendedHpLoss);

        long lost = Math.Max(0, result.UnblockedDamage);
        if (lost == 0) return;
        if (BanActive && Phase == 1 && Creature.IsAlive && CombatState.CurrentSide == CombatSide.Player)
        {
            int lines = ((long)Creature.CurrentHp * 3 <= (long)Creature.MaxHp * 2 ? 1 : 0) |
                        ((long)Creature.CurrentHp * 3 <= Creature.MaxHp ? 2 : 0);
            if ((lines & ~_banLines) != 0)
            {
                _banLines |= lines;
                _banPending = true;
            }
        }

        if (_spinWindow != 0 && Phase == 2 && CombatState.CurrentSide == CombatSide.Player)
        {
            int before = SpinCircles;
            _spinDamage += lost;
            if (before != SpinCircles)
            {
                Creature.GetPower<PpySpinnerPower>()?.Refresh();
                PpyPresentation.Cue(this, "spin_tick");
                if (NextMove == _spinFinish)
                {
                    SetIntents(_spinFinish, SpinIntents());
                    await RefreshIntent();
                }
            }
        }

        if (RankingActive && source is { Type: CardType.Attack } && dealer?.Player is { } player)
        {
            if (!_scores.TryGetValue(player, out var board))
                _scores[player] = board = [];
            board[source.Id] = board.GetValueOrDefault(source.Id) + lost;
        }
    }

    internal async Task EnemyTurn()
    {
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

    internal PippiTempoCombat.AdaptedMove? TempoMove(MoveState native, MoveState candidate)
    {
        if (Rising || _forcedTurn || native == _rise)
            return null;
        (decimal damage, int hits) = (Phase, candidate.Id) switch
        {
            (0, "WARMUP") => (Light ? 18 : 32, 1),
            (0, "WARMUP_FINISH") => (Light ? 12 : 20, 1),
            (1, "TIMING_STREAM") => (Light ? 3 : 4, 12),
            (1, "TIMING_HEAVY") => (Light ? 50 : 80, 1),
            (2, "SPIN_HEAVY") => (Light ? 58 : 100, 1),
            (3, "RANK_STREAM") => (Light ? 6 : 4, Light ? 8 : 12),
            (3, "RANK_HEAVY") => (HeavyBase, 1),
            _ => (0m, 0)
        };
        if (hits == 0)
            return null;
        return new(candidate.Intents.OfType<AttackIntent>().ToArray(), targets => Attack(targets, damage, hits));
    }

    private async Task Attack(IReadOnlyList<Creature> _, decimal amount, int hits = 1, bool heavy = false,
        string? gesture = null)
    {
        string motion = gesture ?? (heavy ? Phase switch { 2 => "orbit", 3 => "collapse", _ => "drop" }
            : hits > 1 ? "stream" : "strike");
        bool custom = PpyPresentation.HasStage(this);
        await PpyPresentation.Move(this, motion);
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
            PpyPresentation.ReleaseStrike(this);
        }
    }

    private async Task Block(int amount)
    {
        await PpyPresentation.Move(this, "block");
        await CreatureCmd.GainBlock(Creature, BanchoCombat.HasKick(CombatState) ? (amount + 1) / 2 : amount,
            ValueProp.Unpowered, null);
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
            else if (applied is StrengthPower) PpyPresentation.Cue(this, "strength");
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

    private sealed record AttackRecord(CardModel Card, int[] Hits);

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
