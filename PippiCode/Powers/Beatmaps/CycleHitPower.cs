using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;
using Pippi.PippiCode.Character;

namespace Pippi.PippiCode.Powers;

public sealed class CycleHitPower : InstancedPippiPower
{
    private Node2D? _baseball;

    public override PowerType Type => PowerType.Debuff;
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("Chance", 50)];

    internal int Chance
    {
        get => DynamicVars["Chance"].IntValue;
        set => DynamicVars["Chance"].BaseValue = value;
    }

    public override Task AfterApplied(Creature? applier, CardModel? cardSource)
    {
        if (applier?.Player?.Character is global::Pippi.PippiCode.Character.Pippi)
            _baseball = PippiTargetMark.Attach(Owner, TargetMark.CycleHit, Amount);
        return Task.CompletedTask;
    }

    public override async Task AfterSideTurnEnd(PlayerChoiceContext context, CombatSide side, IEnumerable<Creature> participants)
    {
        if (!participants.Contains(Owner))
            return;
        await PowerCmd.Decrement(this);
        PippiTargetMark.Remaining(_baseball, Amount);
    }

    public override Task AfterRemoved(Creature oldOwner)
    {
        PippiTargetMark.Release(_baseball);
        _baseball = null;
        return Task.CompletedTask;
    }

    [HarmonyPatch(typeof(CreatureCmd), nameof(CreatureCmd.Damage), [typeof(PlayerChoiceContext),
        typeof(IEnumerable<DamageTargetData>), typeof(decimal), typeof(ValueProp), typeof(Creature),
        typeof(CardModel), typeof(CardPlay), typeof(ModifyDamageHookType)])]
    private static class Redirect
    {
        private static void Prefix(ref IEnumerable<DamageTargetData> targetData, ValueProp props, Creature? dealer)
        {
            if (dealer?.CombatState is not { } combat || !props.IsPoweredAttack() ||
                !dealer.HasPower<CycleHitPower>())
                return;
            var marks = dealer.Powers.OfType<CycleHitPower>().ToArray();
            var allies = combat.HittableEnemies.Where(enemy => enemy.Side == dealer.Side && enemy != dealer).ToArray();
            var rng = combat.RunState.Rng.CombatTargets;
            var hits = targetData.ToArray();
            for (int i = 0; i < hits.Length; i++)
            {
                if (hits[i].target.Side == dealer.Side || marks.FirstOrDefault(mark => rng.NextInt(100) < mark.Chance) is not { } applied)
                    continue;
                hits[i] = hits[i] with { target = allies.Length == 0 ? dealer : allies[rng.NextInt(allies.Length)] };
                if (applied._baseball is not null)
                {
                    PippiTargetMark.React(applied._baseball);
                    PippiSkillDisplay.CycleRedirect(dealer, hits[i].target);
                }
            }
            targetData = hits;
        }
    }
}
