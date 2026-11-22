using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;

namespace Pippi.PippiCode.Cards;

public sealed class Ooparts() : BeatmapCard(1, CardType.Attack, CardRarity.Rare, TargetType.AllEnemies)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DamageVar(10, ValueProp.Move),
        new DynamicVar("StrengthLoss", 4), new DynamicVar("DexterityLoss", 5), new DynamicVar("Times", 5)];

    protected override async Task PlayBeatmap(PlayerChoiceContext context, CardPlay play)
    {
        var combat = CombatState!;
        await CreateAttack(play).TargetingAllOpponents(combat).Execute(context);
        foreach (var enemy in combat.HittableEnemies.ToArray())
        {
            await PowerCmd.Apply<StrengthPower>(context, enemy, -DynamicVars["StrengthLoss"].IntValue, Owner.Creature, this);
            await PowerCmd.Apply<DexterityPower>(context, enemy, -DynamicVars["DexterityLoss"].IntValue, Owner.Creature, this);
            for (int i = 0; i < DynamicVars["Times"].IntValue && enemy.IsAlive; i++)
            {
                await PowerCmd.Apply<VulnerablePower>(context, enemy, 1, Owner.Creature, this);
                await PowerCmd.Apply<WeakPower>(context, enemy, 1, Owner.Creature, this);
            }
        }
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(10);
        DynamicVars["StrengthLoss"].UpgradeValueBy(2);
        DynamicVars["DexterityLoss"].UpgradeValueBy(2);
        DynamicVars["Times"].UpgradeValueBy(2);
    }
}
