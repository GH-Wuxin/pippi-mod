using Pippi.PippiCode.Difficulty;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;

namespace Pippi.PippiCode.Powers;

public sealed class HardRockPower : PippiPower
{
    private int _lastGrantRound;

    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Single;
    // Reviving enemies keep the same combat-round schedule across phases.
    public override bool ShouldPowerBeRemovedAfterOwnerDeath() => false;
    public override string CustomPackedIconPath => $"{MainFile.ResPath}/images/ui/hard_rock.png";
    public override string CustomBigIconPath => CustomPackedIconPath;
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromPower<StrengthPower>()];
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DynamicVar("FirstRound", 0), new DynamicVar("FirstStrength", 0),
         new DynamicVar("SecondRound", 0), new DynamicVar("SecondStrength", 0)];

    protected override string SmartDescriptionLocKey
    {
        get
        {
            var run = IsMutable ? Owner?.CombatState?.RunState : null;
            if (IsMutable && Owner?.Monster is Act4.Ppy)
                return Id.Entry + (PippiChallengeModes.Whitecar(run) ? ".fourthWhitecar" : ".fourth");
            if (run == null || !PippiChallengeModes.Whitecar(run))
                return base.SmartDescriptionLocKey;

            return run.CurrentActIndex switch
            {
                0 => Id.Entry + ".whitecarAct1",
                1 => Id.Entry + ".whitecarAct2",
                2 => Id.Entry + ".whitecarAct3",
                _ => base.SmartDescriptionLocKey
            };
        }
    }

    public override Task AfterApplied(Creature? applier, CardModel? cardSource)
    {
        var (firstRound, firstStrength, secondRound, secondStrength) = Owner.CombatState!.RunState.CurrentActIndex switch
        {
            0 => (2, 1, 4, 1),
            1 => (1, 1, 4, 2),
            2 => (2, 3, 5, 6),
            _ => (0, 0, 0, 0)
        };
        DynamicVars["FirstRound"].BaseValue = firstRound;
        DynamicVars["FirstStrength"].BaseValue = firstStrength;
        DynamicVars["SecondRound"].BaseValue = secondRound;
        DynamicVars["SecondStrength"].BaseValue = secondStrength;
        return Task.CompletedTask;
    }

    public override async Task BeforeSideTurnStart(PlayerChoiceContext choiceContext, CombatSide side,
        IReadOnlyList<Creature> participants, ICombatState combatState)
    {
        int round = combatState.RoundNumber;
        if (side != CombatSide.Player || round <= _lastGrantRound || !Owner.IsAlive) return;

        int strength;
        if (Owner.Monster is Act4.Ppy)
        {
            strength = PippiChallengeSchedule.FourthStrength(round, PippiChallengeModes.Whitecar(combatState.RunState));
            if (strength == 0) return;
        }
        else if (PippiChallengeModes.Whitecar(combatState.RunState))
        {
            strength = PippiChallengeSchedule.WhitecarStrength(combatState.RunState.CurrentActIndex, round);
            if (strength == 0) return;
        }
        else if (round == DynamicVars["FirstRound"].IntValue) strength = DynamicVars["FirstStrength"].IntValue;
        else if (round == DynamicVars["SecondRound"].IntValue) strength = DynamicVars["SecondStrength"].IntValue;
        else return;

        _lastGrantRound = round;
        Flash();
        await PowerCmd.Apply<StrengthPower>(choiceContext, Owner, strength, Owner, null);
    }
}
