using BaseLib.Abstracts;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Ascension;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using MegaCrit.Sts2.Core.Runs;
using Pippi.PippiCode.Character;
using Pippi.PippiCode.Difficulty;

namespace Pippi.PippiCode.Monsters;

public sealed class ApproachBug : CustomMonsterModel
{
    // Assigned while building the encounter, before the move graph is created.
    // A dead partner never changes this bug's number or the phase of its loop.
    private bool second;
    internal bool Second
    {
        get => second;
        set { AssertMutable(); second = value; }
    }

    private static bool Deadly => AscensionHelper.HasAscension(AscensionLevel.DeadlyEnemies);
    internal bool Medley {get;set;}
    private int TapDamage => Medley?RhythmMonster.Rules.Hit(4,6): ApproachBugRules.TapDamage(LightMode.Current, Deadly);
    private int PerfectDamage => Medley?RhythmMonster.Rules.Hit(20,28): ApproachBugRules.PerfectDamage(LightMode.Current, Deadly);
    public override int MinInitialHp => Medley?RhythmMonster.Rules.Hp(92,175):ApproachBugRules.Health(LightMode.Current,
        AscensionHelper.HasAscension(AscensionLevel.ToughEnemies));
    public override int MaxInitialHp => MinInitialHp;
    public override string CustomVisualPath => MainFile.ResPath + "/scenes/monsters/approach_bug.tscn";
    public override bool HasDeathSfx => false;
    public override bool ShouldFadeAfterDeath => false;
    public override float DeathAnimLengthOverride => .67f;

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var tap = new MoveState(ApproachBugRules.Tap, targets => Strike(targets, false),
            new SingleAttackIntent(TapDamage));
        var close = new MoveState(ApproachBugRules.Close, CloseCircle, new BuffIntent());
        var perfect = new MoveState(ApproachBugRules.Perfect, targets => Strike(targets, true),
            new SingleAttackIntent(PerfectDamage));
        if(Medley)
        {
            var wait=new MoveState("REST_MOVE",_=>Task.CompletedTask,new StunIntent());
            perfect.FollowUpState=tap; tap.FollowUpState=wait; wait.FollowUpState=close; close.FollowUpState=perfect;
            return new MonsterMoveStateMachine([tap,close,perfect,wait],perfect);
        }
        tap.FollowUpState = close;
        close.FollowUpState = perfect;
        perfect.FollowUpState = tap;
        return new MonsterMoveStateMachine([tap, close, perfect], Second ? close : tap);
    }

    private async Task Strike(IReadOnlyList<Creature> targets, bool perfect)
    {
        var motion = await PaintedMonsterView.WindUp(this, perfect ? "perfect" : "tap", targets);
        try
        {
            motion.Contact();
            await DamageCmd.Attack(perfect ? PerfectDamage : TapDamage).FromMonster(this)
                .WithNoAttackerAnim().WithHitFx(perfect ? "vfx/vfx_attack_blunt" : "vfx/vfx_attack_slash")
                .Execute(null);
        }
        finally
        {
            await motion.Recover();
        }
    }

    private async Task CloseCircle(IReadOnlyList<Creature> targets)
    {
        var motion = await PaintedMonsterView.WindUp(this, "close", []);
        try
        {
            motion.Contact();
            int amount = Medley ? RhythmMonster.Rules.Tier(4,6)*(RhythmMonster.Rules.White?2:1) : ApproachBugRules.Strength(PippiChallengeModes.Whitecar(RunManager.Instance.DebugOnlyGetState()));
            await PowerCmd.Apply<VigorPower>(new ThrowingPlayerChoiceContext(), Creature, amount, Creature, null);
        }
        finally
        {
            await motion.Recover();
        }
    }
}
