using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using Pippi.PippiCode.Powers;
using Pippi.PippiCode.Character;

namespace Pippi.PippiCode.Cards;

public sealed class SeeYouNextTime() : PippiCard(1, CardType.Power, CardRarity.Rare, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> StandardVars => [new HealVar(6), new DynamicVar("Recovery", 3)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var state = RareCombatState.For(Owner);
        state.RecoveryTier = Math.Max(state.RecoveryTier, IsUpgraded ? 2 : 1);
        int tier = state.RecoveryTier;
        if (Owner.Creature.GetPower<SeeYouNextTimePower>() is { } existing)
            existing.SetAmount(Math.Max(existing.Amount, tier));
        else
            await PowerCmd.Apply<SeeYouNextTimePower>(choiceContext, Owner.Creature, tier, Owner.Creature, this);
        if (state.RecoveryStarted)
            return;
        state.RecoveryStarted = true;
        state.RecoveryStartedOn = Owner.PlayerCombatState!.TurnNumber;
        state.RecoveryTurnsLeft = Light ? 3 : 6;
        state.RecoverySpent = DynamicVars.Heal.IntValue;
        int hp = Owner.Creature.CurrentHp;
        await CreatureCmd.Heal(Owner.Creature, DynamicVars.Heal.BaseValue);
        if (Owner.Creature.CurrentHp > hp)
            PippiPowerDisplay.Signal(Owner.Creature, PowerStyle.SeeYouNextTime);
    }

    protected override void UpgradeStandard()
    {
        DynamicVars.Heal.UpgradeValueBy(3);
        DynamicVars["Recovery"].UpgradeValueBy(1);
    }
}
