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
        await CreateAttack(play).TargetingAllOpponents(combat).ExecutePresented(context, this);
        foreach (var enemy in combat.HittableEnemies.ToArray())
        {
            int strength = enemy.GetPowerAmount<StrengthPower>();
            int dexterity = enemy.GetPowerAmount<DexterityPower>();
            int vulnerable = enemy.GetPowerAmount<VulnerablePower>();
            int weak = enemy.GetPowerAmount<WeakPower>();
            await PowerCmd.Apply<StrengthPower>(context, enemy, -DynamicVars["StrengthLoss"].IntValue, Owner.Creature, this, silent: true);
            await PowerCmd.Apply<DexterityPower>(context, enemy, -DynamicVars["DexterityLoss"].IntValue, Owner.Creature, this, silent: true);
            bool stripped = enemy.GetPowerAmount<StrengthPower>() < strength || enemy.GetPowerAmount<DexterityPower>() < dexterity;
            for (int i = 0; i < DynamicVars["Times"].IntValue && enemy.IsAlive; i++)
            {
                await PowerCmd.Apply<VulnerablePower>(context, enemy, 1, Owner.Creature, this, silent: true);
                await PowerCmd.Apply<WeakPower>(context, enemy, 1, Owner.Creature, this, silent: true);
            }
            if (stripped || enemy.GetPowerAmount<VulnerablePower>() > vulnerable || enemy.GetPowerAmount<WeakPower>() > weak)
            {
                SfxCmd.Play("event:/sfx/debuff");
                PippiAttackAccents.Show(enemy, stripped ? AttackAccent.MetalFlecks : AttackAccent.Fracture);
            }
        }
    }

    // This hook reports the amount after Artifact and all power modifiers, including a loss that reaches zero.
    // Measuring the requested amount (or testing the returned power for null) would incorrectly grant Strength later.
    public override Task AfterPowerAmountChanged(PlayerChoiceContext context, PowerModel power,
        decimal amount, Creature? applier, CardModel? cardSource)
    {
        if (cardSource == this && power is StrengthPower && amount < 0 && power.Owner.Side != Owner.Creature.Side)
            RareCombatState.RecordTemporaryStrength(power.Owner, (int)-amount);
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
