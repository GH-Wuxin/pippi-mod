using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Commands.Builders;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;
using BaseLib.Utils;
using Pippi.PippiCode.Character;

namespace Pippi.PippiCode.Powers;

public sealed class AutopilotModPower : RareBuff
{
    private sealed record DirectedPlay(Creature Target, bool ContinueFromLeft);
    private static readonly SpireField<CardModel, DirectedPlay?> DirectedPlays = new(() => null);
    protected override object InitInternalData() => new Stack<bool>();
    private Stack<bool> AttackKinds => GetInternalData<Stack<bool>>();

    internal static Creature? Leftmost(ICombatState combat) => PippiFight.EnemiesFromLeft(combat).FirstOrDefault();

    internal static Creature? LowestEnemy(Creature owner) => owner.CombatState?.HittableEnemies.MinBy(enemy => enemy.CurrentHp);

    internal static bool IsAimedAttack(CardModel card) =>
        card.Type == CardType.Attack && card.TargetType is TargetType.AnyEnemy or TargetType.RandomEnemy;

    internal static async Task PlayDirected(PlayerChoiceContext context, CardModel card, Creature target, bool continueFromLeft)
    {
        if (!IsAimedAttack(card))
        {
            await CardCmd.AutoPlay(context, card, null);
            return;
        }
        var previous = DirectedPlays[card];
        DirectedPlays[card] = new DirectedPlay(target, continueFromLeft);
        try
        {
            await CardCmd.AutoPlay(context, card, card.TargetType == TargetType.AnyEnemy ? target : null);
        }
        finally
        {
            DirectedPlays[card] = previous;
        }
    }

    internal static Creature? ForcedTarget(CardModel card)
    {
        if (!card.IsMutable || card.CombatState is not { } combat || !IsAimedAttack(card))
            return null;
        if (card.Owner.Creature.HasPower<AutopilotModPower>())
            return LowestEnemy(card.Owner.Creature);
        if (DirectedPlays[card] is { } play)
            return play.ContinueFromLeft && !play.Target.IsHittable ? Leftmost(combat) : play.Target;
        return null;
    }

    [HarmonyPatch(typeof(Hook), nameof(Hook.BeforeCardPlayed))]
    private static class LockResolutionTarget
    {
        private static readonly Action<CardPlay, Creature?> SetPlayTarget =
            AccessTools.MethodDelegate<Action<CardPlay, Creature?>>(AccessTools.PropertySetter(typeof(CardPlay), nameof(CardPlay.Target)));
        private static readonly Action<CardModel, Creature?> SetCardTarget =
            AccessTools.MethodDelegate<Action<CardModel, Creature?>>(AccessTools.PropertySetter(typeof(CardModel), nameof(CardModel.CurrentTarget)));

        [HarmonyPriority(Priority.First)]
        private static void Prefix(CardPlay cardPlay)
        {
            if (cardPlay.Card.TargetType == TargetType.AnyEnemy && ForcedTarget(cardPlay.Card) is { } target)
            {
                SetPlayTarget(cardPlay, target);
                SetCardTarget(cardPlay.Card, target);
            }
        }
    }

    public override Task BeforeAttack(AttackCommand command)
    {
        if (command.Attacker == Owner)
        {
            bool aimed = command.IsSingleTargeted || command.IsRandomlyTargeted;
            AttackKinds.Push(aimed);
        }
        return Task.CompletedTask;
    }

    public override Task AfterAttack(PlayerChoiceContext choiceContext, AttackCommand command)
    {
        if (command.Attacker == Owner && AttackKinds.Count > 0)
            AttackKinds.Pop();
        return Task.CompletedTask;
    }

    public override decimal ModifyDamageAdditive(Creature? target, decimal amount, ValueProp props,
        Creature? dealer, CardModel? cardSource, CardPlay? cardPlay) =>
        AimsDamage(props, dealer, cardSource) ? Amount : 0;

    public override Task AfterDamageGiven(PlayerChoiceContext context, Creature? dealer, DamageResult result,
        ValueProp props, Creature target, CardModel? cardSource)
    {
        if (target.Side != Owner.Side && AimsDamage(props, dealer, cardSource))
            PippiPowerDisplay.Signal(Owner, PowerStyle.Autopilot, hit: result.Receiver);
        return Task.CompletedTask;
    }

    private bool AimsDamage(ValueProp props, Creature? dealer, CardModel? source) =>
        dealer == Owner && props.IsPoweredAttack() && source is not null && IsAimedAttack(source) &&
        (AttackKinds.Count == 0 || AttackKinds.Peek());

    [HarmonyPatch]
    private static class LockCardTarget
    {
        private static IEnumerable<System.Reflection.MethodBase> TargetMethods()
        {
            yield return AccessTools.Method(typeof(CardModel), nameof(CardModel.TryManualPlay));
            yield return AccessTools.Method(typeof(CardModel), nameof(CardModel.OnPlayWrapper));
        }

        private static void Prefix(CardModel __instance, ref Creature? target)
        {
            if (__instance.TargetType == TargetType.AnyEnemy && ForcedTarget(__instance) is { } forced)
                target = forced;
        }
    }

    [HarmonyPatch(typeof(CardCmd), nameof(CardCmd.AutoPlay))]
    private static class LockAutoPlayTarget
    {
        private static void Prefix(CardModel card, ref Creature? target)
        {
            if (card.TargetType == TargetType.AnyEnemy && ForcedTarget(card) is { } forced)
                target = forced;
        }
    }

    // Some native and cross-character attacks deal single hits directly, without AttackCommand.
    [HarmonyPatch(typeof(CreatureCmd), nameof(CreatureCmd.Damage), [typeof(PlayerChoiceContext),
        typeof(IEnumerable<DamageTargetData>), typeof(decimal), typeof(ValueProp), typeof(Creature),
        typeof(CardModel), typeof(CardPlay), typeof(ModifyDamageHookType)])]
    private static class LockDirectDamage
    {
        private static void Prefix(ref IEnumerable<DamageTargetData>? targetData, ValueProp props,
            Creature? dealer, CardModel? cardSource)
        {
            if (targetData is null || cardSource is null || dealer?.GetPower<AutopilotModPower>() is not { } pilot ||
                pilot.AttackKinds.Count != 0 || !props.IsPoweredAttack() || !IsAimedAttack(cardSource))
                return;
            var hits = targetData as IReadOnlyList<DamageTargetData> ?? targetData.ToArray();
            targetData = hits;
            if (hits.Count == 1 && hits[0].target.Side != dealer.Side && ForcedTarget(cardSource) is { } weakest)
                targetData = [hits[0] with { target = weakest }];
        }
    }

    [HarmonyPatch(typeof(AttackCommand), nameof(AttackCommand.TargetingRandomOpponents))]
    private static class LockRandomTarget
    {
        private static bool Prefix(AttackCommand __instance, ref AttackCommand __result)
        {
            if (__instance.ModelSource is not CardModel card || ForcedTarget(card) is not { } target)
                return true;
            __result = __instance.Targeting(target);
            return false;
        }
    }

    // The engine requests the live targets here before each individual damage segment.
    [HarmonyPatch(typeof(AttackCommand), "GetPossibleTargets")]
    private static class RetargetEachHit
    {
        private static void Postfix(AttackCommand __instance, ref IReadOnlyList<Creature> __result)
        {
            if ((__instance.IsSingleTargeted || __instance.IsRandomlyTargeted) && __instance.ModelSource is CardModel card &&
                ForcedTarget(card) is { } target)
            {
                __result = [target];
                PippiPowerDisplay.Refresh(card.Owner.Creature);
            }
        }
    }
}
