using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.Powers;
using Pippi.PippiCode.Character;

namespace Pippi.PippiCode.Cards;

public sealed class OffBeat() : PippiCard(1, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy)
{
    private const int PeakBonus = 4;

    protected override IEnumerable<DynamicVar> StandardVars =>
        [new PeakDamageVar(14, PeakBonus), new DynamicVar("Weak", 2)];
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.FromPower<WeakPower>()];

    protected override Task OnPlay(PlayerChoiceContext context, CardPlay play) =>
        Light ? Character.ChartRules.For(play.Player).Play(context, play) : PlayStandard(context, play);

    private async Task PlayStandard(PlayerChoiceContext context, CardPlay play)
    {
        await PippiCardAttacks.AttackTarget(context, this, play, PeakBonus);
        if (play.Target is { IsAlive: true } target)
            await PowerCmd.Apply<WeakPower>(context, target, DynamicVars["Weak"].IntValue, Owner.Creature, this);
    }

    protected override void UpgradeStandard()
    {
        DynamicVars.Damage.UpgradeValueBy(5);
        DynamicVars["Weak"].UpgradeValueBy(1);
    }
}
