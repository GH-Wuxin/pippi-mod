using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models;
using Pippi.PippiCode.Character;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using Pippi.PippiCode.Powers;
using MegaCrit.Sts2.Core.ValueProps;

namespace Pippi.PippiCode.Cards;

public sealed class Fingerlock() : PippiCard(1, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy)
{
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromPower<StrengthPower>()];

    protected override IEnumerable<DynamicVar> StandardVars =>
        [new PeakDamageVar(16, 5), new DynamicVar("StrengthLoss", 5)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        ArgumentNullException.ThrowIfNull(cardPlay.Target);
        await PippiCardAttacks.AttackTarget(choiceContext, this, cardPlay, 5);
        if (cardPlay.Target.IsAlive)
            await PowerCmd.Apply<FingerlockPower>(choiceContext, cardPlay.Target,
                DynamicVars["StrengthLoss"].IntValue, Owner.Creature, this);
    }

    protected override void UpgradeStandard()
    {
        DynamicVars.Damage.UpgradeValueBy(6);
        DynamicVars["StrengthLoss"].UpgradeValueBy(3);
    }
}
