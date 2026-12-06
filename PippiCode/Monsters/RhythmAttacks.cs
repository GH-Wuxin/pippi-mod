using System.Runtime.CompilerServices;
using HarmonyLib;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Commands.Builders;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;

namespace Pippi.PippiCode.Monsters;

public abstract partial class RhythmMonster
{
    internal virtual IReadOnlyList<AbstractIntent> DisplayIntents(MoveState move) => move.Intents;
    internal virtual int GainBeforeBonus(string move) => 0;
    internal virtual bool SkipBonus => false;
    protected MoveState Move(string id) => (MoveState)MoveStateMachine!.States[id];
    protected void Follow(string next) => NextMove.FollowUpState = Move(next);

    // Native FromMonster targets the entire party. Restrict only explicitly tagged
    // commands. The engine still owns each hit, retaliation, block, history and death.
    private static readonly ConditionalWeakTable<AttackCommand, HashSet<Creature>> Recipients = new();

    [HarmonyPatch(typeof(AttackCommand), "GetPossibleTargets")]
    private static class PersonalAttacks
    {
        private static void Postfix(AttackCommand __instance, ref IReadOnlyList<Creature> __result)
        {
            if (Recipients.TryGetValue(__instance, out var allowed))
                __result = __result.Where(allowed.Contains).ToArray();
        }
    }

    protected readonly record struct Part(int Damage, int Hits, string Pose, IReadOnlyList<Creature>? Only = null);

    // Adjacent groups with different damage share one wind-up and one recovery.
    protected async Task<bool> Volley(IReadOnlyList<Creature> targets, params Part[] parts)
    {
        int count = parts.Sum(p => p.Hits), beat = 0;
        bool lost = false;
        InSequence = count > 1;
        PaintedMonsterView.Motion motion = default;
        try
        {
            foreach (var part in parts)
            {
                var recipients = part.Only ?? targets;
                if (part.Hits <= 0 || !Creature.IsAlive || !recipients.Any(t => t.IsAlive)) continue;
                var command = DamageCmd.Attack(part.Damage).FromMonster(this).WithNoAttackerAnim()
                    .WithHitCount(part.Hits).AfterAttackerAnim(async () =>
                    {
                        var pose = part.Pose.EndsWith('#') ? part.Pose[..^1] + (beat + 1) : part.Pose;
                        motion = await PaintedMonsterView.WindUp(this, pose, recipients, ++beat, count);
                        motion.Contact();
                    });
                if (part.Only != null) Recipients.Add(command, part.Only.ToHashSet());
                await command.Execute(null);
                lost |= command.Results.SelectMany(h => h).Any(r => r.Receiver.IsPlayer && r.UnblockedDamage > 0);
            }
            return lost;
        }
        finally
        {
            InSequence = false;
            motion.EndSequence();
            await motion.Recover();
        }
    }
}
