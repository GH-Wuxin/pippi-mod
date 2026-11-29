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
    public override PowerType Type => PowerType.Debuff;
    public override string CustomPackedIconPath => MainFile.ResPath + "/images/ui/combo.tres";
    public override string CustomBigIconPath => CustomPackedIconPath;
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("Chance", 50)];

    internal int Chance
    {
        get => DynamicVars["Chance"].IntValue;
        set => DynamicVars["Chance"].BaseValue = value;
    }

    public override Task AfterSideTurnEnd(PlayerChoiceContext context, CombatSide side, IEnumerable<Creature> participants) =>
        participants.Contains(Owner) ? PowerCmd.Decrement(this) : Task.CompletedTask;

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
                if (hits[i].target.Side == dealer.Side || !marks.Any(mark => rng.NextInt(100) < mark.Chance))
                    continue;
                hits[i] = hits[i] with { target = allies.Length == 0 ? dealer : allies[rng.NextInt(allies.Length)] };
                PippiSkillDisplay.Accent(SkillStyle.CycleHit, SkillCue.Effect, dealer, hits[i].target);
            }
            targetData = hits;
        }
    }
}
