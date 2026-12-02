using Godot;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;
using Pippi.PippiCode.Character;
using Pippi.PippiCode.Powers;

namespace Pippi.PippiCode.Cards;

public sealed class TouchDeviceMod() : PippiModCard(2, CardType.Attack, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> StandardVars => [new DamageVar(40, ValueProp.Move), new DynamicVar("Taps", 3)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var target = cardPlay.Target;
        Creature? previous = null;
        var tablet = PippiSignatureAttack.OpenTouchTablet(Owner.Creature, DynamicVars["Taps"].IntValue);
        try
        {
            for (int tap = 0; tap < DynamicVars["Taps"].IntValue && !CombatManager.Instance.IsOverOrEnding; tap++)
            {
                if (AutopilotModPower.ForcedTarget(this) is { } forced)
                    target = forced;
                else if (tap > 0 || target?.IsHittable != true)
                    target = cardPlay.IsAutoPlay ? Owner.RunState.Rng.CombatTargets.NextItem(CombatState!.HittableEnemies)
                        : await TouchTargetChoice.Pick(choiceContext, Owner, previous, tap + 1, DynamicVars["Taps"].IntValue);
                if (target?.IsHittable != true)
                    break;
                await CreateAttack(cardPlay).Targeting(target).ExecutePresented(choiceContext, this, tap, target);
                previous = target;
            }
        }
        finally
        {
            if (GodotObject.IsInstanceValid(tablet))
                tablet!.Call("stow");
        }
    }

    protected override void UpgradeStandard()
    {
        DynamicVars.Damage.UpgradeValueBy(10);
        DynamicVars["Taps"].UpgradeValueBy(1);
    }
}
