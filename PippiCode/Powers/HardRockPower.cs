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
    private int _phase = -1;
    private int _phaseRound;
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("Gain", 1)];
    protected override string SmartDescriptionLocKey
    {
        get
        {
            if (!IsMutable || Owner?.CombatState?.RunState is not { } run) return base.SmartDescriptionLocKey;
            bool whitecar = PippiChallengeModes.Whitecar(run);
            if (Owner.Monster is Act4.Ppy) return Id.Entry + (whitecar ? ".fourthWhitecar" : ".fourth");
            return whitecar ? $"{Id.Entry}.whitecarAct{run.CurrentActIndex + 1}" : base.SmartDescriptionLocKey;
        }
    }

    public override Task AfterApplied(Creature? applier, CardModel? cardSource)
    {
        DynamicVars["Gain"].BaseValue = Owner.CombatState!.RunState.CurrentActIndex + 1;
        return Task.CompletedTask;
    }

    public override async Task BeforeSideTurnStart(PlayerChoiceContext choiceContext, CombatSide side,
        IReadOnlyList<Creature> participants, ICombatState combatState)
    {
        int round = combatState.RoundNumber;
        if (side != CombatSide.Player || round <= _lastGrantRound || !Owner.IsAlive) return;

        _lastGrantRound = round;
        int act = combatState.RunState.CurrentActIndex;
        bool whitecar = PippiChallengeModes.Whitecar(combatState.RunState);
        if (Owner.Monster is Act4.Ppy boss)
        {
            if (boss.Rising) return;
            if (!whitecar)
            {
                if (_phase != boss.Phase) { _phase = boss.Phase; _phaseRound = 0; }
                round = ++_phaseRound;
            }
            act = 3;
        }
        int strength = PippiChallengeSchedule.Strength(act, round, whitecar);
        if (strength == 0) return;
        Flash();
        await PowerCmd.Apply<StrengthPower>(choiceContext, Owner, strength, Owner, null);
    }
}
