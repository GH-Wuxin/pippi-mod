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
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DamageVar(40, ValueProp.Move), new DynamicVar("Taps", 3)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var target = cardPlay.Target;
        Creature? previous = null;
        for (int tap = 0; tap < DynamicVars["Taps"].IntValue && !CombatManager.Instance.IsOverOrEnding; tap++)
        {
            if (AutopilotModPower.ForcedTarget(this) is { } forced)
                target = forced;
            else if (tap > 0 || target?.IsHittable != true)
                target = cardPlay.IsAutoPlay ? Owner.RunState.Rng.CombatTargets.NextItem(CombatState!.HittableEnemies)
                    : await TouchTargetChoice.Pick(choiceContext, Owner, previous, tap + 1, DynamicVars["Taps"].IntValue);
            if (target?.IsHittable != true)
                break;
            if (PippiBalance.FirstResolution(cardPlay) && previous is not null && target != previous)
                await GainCombo(choiceContext, cardPlay, 30);
            await CreateAttack(cardPlay).Targeting(target).Execute(choiceContext);
            previous = target;
        }
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(10);
        DynamicVars["Taps"].UpgradeValueBy(1);
    }
}
