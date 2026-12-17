using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.Powers;
using Pippi.PippiCode.Powers;

namespace Pippi.PippiCode.Cards;

public sealed class OffsetShift() : PippiCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.AllEnemies)
{
    private const int Payment = 30;
    protected override bool IsPlayable => CombatState is null || !Light || Character.ChartRules.CanPay(Owner, Payment);
    public override bool ShouldPlay(MegaCrit.Sts2.Core.Models.CardModel card, AutoPlayType autoPlayType) =>
        card != this || IsPlayable;

    protected override IEnumerable<DynamicVar> StandardVars =>
        [new PowerVar<WeakPower>("Weak", 2), new PowerVar<VulnerablePower>("Vulnerable", 2)];
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromPower<BpmPower>()];

    protected override Task OnPlay(PlayerChoiceContext context, CardPlay play) =>
        Light ? Character.ChartRules.For(play.Player).Play(context, play) : PlayStandard(context, play);

    private async Task PlayStandard(PlayerChoiceContext context, CardPlay play)
    {
        var self = Owner.Creature;
        var targets = CombatState!.HittableEnemies.ToArray();
        if (targets.Length == 0) return;
        await PowerCmd.Apply<WeakPower>(context, targets, DynamicVars["Weak"].IntValue, self, this);

        int floor = self.HasPower<FreedomDivePower>() ? FreedomDivePower.Floor : BpmPower.StartingBpm;
        int before = CurrentBpm;
        if (before < floor + Payment || self.GetPower<BpmPower>() is not { } bpm) return;
        await PowerCmd.ModifyAmount(context, bpm, -Payment, self, this);
        if (before - CurrentBpm >= Payment)
            await PowerCmd.Apply<VulnerablePower>(context, targets.Where(t => t.IsHittable),
                DynamicVars["Vulnerable"].IntValue, self, this);
    }

    protected override void UpgradeStandard()
    {
        DynamicVars["Weak"].UpgradeValueBy(1);
        DynamicVars["Vulnerable"].UpgradeValueBy(1);
    }
}
