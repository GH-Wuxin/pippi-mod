using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Models;
using Pippi.PippiCode.Powers;
using Pippi.PippiCode.Character;

namespace Pippi.PippiCode.Cards;

public sealed class Ooparts() : BeatmapCard(1, CardType.Attack, CardRarity.Rare, TargetType.AllEnemies)
{
    protected override IEnumerable<DynamicVar> StandardVars => [new DamageVar(10, ValueProp.Move),
        new DynamicVar("StrengthLoss", 4), new DynamicVar("DexterityLoss", 5), new DynamicVar("Times", 5)];

    protected override async Task PlayBeatmap(PlayerChoiceContext context, CardPlay play)
    {
        var combat = CombatState!;
        await CreateAttack(play).TargetingAllOpponents(combat).BeforeDamage(() =>
        {
            foreach (var enemy in combat.HittableEnemies)
                PippiOopartsBurst.Queue(enemy, groupHit: true);
            return Task.CompletedTask;
        }).ExecutePresented(context, this);
        foreach (var enemy in combat.HittableEnemies.ToArray())
        {
            // Decide from this target's starting debuffs. The first pair from
            // this play must never switch the rest of its stream into a batch.
            bool alreadyMarked = enemy.GetPowerAmount<VulnerablePower>() > 0 && enemy.GetPowerAmount<WeakPower>() > 0;
            await PowerCmd.Apply<StrengthPower>(context, enemy, -DynamicVars["StrengthLoss"].IntValue, Owner.Creature, this);
            await PowerCmd.Apply<DexterityPower>(context, enemy, -DynamicVars["DexterityLoss"].IntValue, Owner.Creature, this);
            // Resolve stat loss first. Remaining Artifact must still intercept
            // each individual application, in the original alternating order.
            int times = DynamicVars["Times"].IntValue;
            int step = alreadyMarked && enemy.GetPowerAmount<ArtifactPower>() == 0 ? Math.Max(1, times) : 1;
            for (int i = 0; i < times && enemy.IsAlive; i += step)
            {
                await PowerCmd.Apply<VulnerablePower>(context, enemy, step, Owner.Creature, this);
                await PowerCmd.Apply<WeakPower>(context, enemy, step, Owner.Creature, this);
            }
        }
    }

    // This hook reports the amount after Artifact and all power modifiers, including a loss that reaches zero.
    // Measuring the requested amount (or testing the returned power for null) would incorrectly grant Strength later.
    public override Task AfterPowerAmountChanged(PlayerChoiceContext context, PowerModel power,
        decimal amount, Creature? applier, CardModel? cardSource)
    {
        if (cardSource != this || power.Owner.Side == Owner.Creature.Side)
            return Task.CompletedTask;

        if (power is StrengthPower && amount < 0)
            RareCombatState.RecordTemporaryStrength(power.Owner, (int)-amount);
        if ((power is StrengthPower or DexterityPower && amount < 0) ||
            (power is VulnerablePower or WeakPower && amount > 0))
            PippiOopartsBurst.Queue(power.Owner);
        return Task.CompletedTask;
    }

    protected override void UpgradeStandard()
    {
        DynamicVars.Damage.UpgradeValueBy(10);
        DynamicVars["StrengthLoss"].UpgradeValueBy(2);
        DynamicVars["DexterityLoss"].UpgradeValueBy(2);
        DynamicVars["Times"].UpgradeValueBy(2);
    }
}
