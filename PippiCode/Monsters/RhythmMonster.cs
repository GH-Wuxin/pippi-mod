using BaseLib.Abstracts;
using Godot;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Ascension;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.ValueProps;
using Pippi.PippiCode.Character;
using Pippi.PippiCode.Difficulty;

namespace Pippi.PippiCode.Monsters;

public abstract partial class RhythmMonster : CustomMonsterModel
{
    internal static FirstActRules Rules => new(LightMode.Current,
        PippiChallengeModes.Whitecar(RunManager.Instance.DebugOnlyGetState()),
        AscensionHelper.HasAscension(AscensionLevel.ToughEnemies),
        AscensionHelper.HasAscension(AscensionLevel.DeadlyEnemies));
    protected abstract string Art { get; }
    public override string CustomVisualPath => MainFile.ResPath + "/scenes/monsters/ensemble/" + Art + ".tscn";
    public override int MaxInitialHp => MinInitialHp;
    public override bool HasDeathSfx => false;
    public override bool ShouldFadeAfterDeath => false;
    public override float DeathAnimLengthOverride => .88f;

    // Preview earlier allies' announced Strength, once per source. Actual
    // attacks always use the raw number and the game's current powers.
    private int supportedRound = -1;
    protected void BeginSupport() => supportedRound = CombatState.RoundNumber;
    internal virtual bool WillSupport(Creature target) => false;
    private decimal Forecast(int raw)
    {
        if (!IsMutable || IsPerformingMove || Creature.CombatState is not { } combat) return raw;
        foreach (var c in combat.Enemies)
        {
            if (c == Creature) break;
            if (c.IsAlive && c.Monster is RhythmMonster ally && ally.supportedRound != combat.RoundNumber &&
                ally.WillSupport(Creature)) raw += Rules.Support;
        }
        return raw;
    }

    protected SingleAttackIntent One(int damage) => new(() => Forecast(damage));
    protected MultiAttackIntent Many(int damage, Func<int> hits) => TempoForecast.Counted(() => Forecast(damage), hits);
    protected static ThrowingPlayerChoiceContext Context() => new();
    protected Task Strength(Creature c, int n) => PowerCmd.Apply<StrengthPower>(Context(), c, n, Creature, null);
    protected static Task Block(Creature c, int n) => CreatureCmd.GainBlock(c, n, ValueProp.Move, null, fast: true);
    protected Creature[] Friends() => CombatState.Enemies.Where(c => c.IsAlive).ToArray();

    protected static MonsterMoveStateMachine Loop(params MoveState[] moves)
    {
        for (int i = 0; i < moves.Length; i++) moves[i].FollowUpState = moves[(i + 1) % moves.Length];
        return new MonsterMoveStateMachine(moves, moves[0]);
    }

    internal Node2D? Stage => Creature.GetCreatureNode()?.Visuals?.GetNodeOrNull<Node2D>("%Visuals");
    internal virtual int Count => 0;
    internal virtual void Sync(Node2D? stage)
    {
        if (stage == null || !stage.IsInsideTree()) return;
        bool hidden = FlashlightDisplay.MaskIntent(Creature);
        stage.Call("sync", Count, hidden ? "" : NextMove.Id, hidden);
    }

    internal async Task Refresh()
    {
        if (!Creature.IsAlive || Creature.CombatState == null) return;
        if (Creature.GetCreatureNode() is { } node) await node.RefreshIntents();
    }

    protected async Task Gesture(string name, IReadOnlyList<Creature> targets, Func<Task> effect)
    {
        var m = await PaintedMonsterView.WindUp(this, name, targets);
        try
        {
            if (!Creature.IsAlive) return;
            m.Contact();
            await effect();
        }
        finally { await m.Recover(); }
    }

    internal bool InSequence {get;private set;}
    protected async Task Attack(IReadOnlyList<Creature> targets, string name, int damage, int count = 1,
        Func<int, string>? beatName = null, Action<IEnumerable<DamageResult>>? observe = null,
        int beatOffset = 0, int? sequenceLength = null)
    {
        int beat = 0;
        InSequence=count>1;
        PaintedMonsterView.Motion m = default;
        try
        {
            var attack = await DamageCmd.Attack(damage).FromMonster(this).WithNoAttackerAnim().WithHitCount(count)
                .AfterAttackerAnim(async () =>
                {
                    string pose=beatName?.Invoke(beat) ?? name;
                    m = await PaintedMonsterView.WindUp(this, pose, targets, beatOffset + ++beat, sequenceLength ?? count);
                    m.Contact();
                }).Execute(null);
            observe?.Invoke(attack.Results.SelectMany(hit => hit));
        }
        finally
        {
            InSequence=false;
            m.EndSequence();
            await m.Recover();
        }
    }
}
