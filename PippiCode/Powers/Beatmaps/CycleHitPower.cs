using Godot;
using MegaCrit.Sts2.Core.Commands.Builders;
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
    private AttackCommand? _redirecting;

    public override Task BeforeAttack(AttackCommand command)
    {
        if (command.Attacker == Owner && _redirecting is null)
            _redirecting = command;
        return Task.CompletedTask;
    }

    public override Task AfterApplied(Creature? applier, CardModel? cardSource)
    {
        if (applier?.Player?.Character is global::Pippi.PippiCode.Character.Pippi)
            _baseball = PippiTargetMark.Attach(Owner, TargetMark.CycleHit, Amount);
        return Task.CompletedTask;
    }

    public override Task AfterAttack(PlayerChoiceContext context, AttackCommand command) =>
        _redirecting == command ? PowerCmd.Remove(this) : Task.CompletedTask;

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
            if (dealer?.CombatState is null || !props.IsPoweredAttack() ||
                !dealer.HasPower<CycleHitPower>())
                return;
            var applied = dealer.GetPower<CycleHitPower>();
            if (applied?._redirecting is null) return;
            var hits = targetData.ToArray();
            for (int i = 0; i < hits.Length; i++)
            {
                if (hits[i].target.Side == dealer.Side) continue;
                hits[i] = hits[i] with { target = dealer };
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
