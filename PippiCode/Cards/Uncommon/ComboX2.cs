using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using Pippi.PippiCode.Character;
using Pippi.PippiCode.Powers;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;

namespace Pippi.PippiCode.Cards;

public sealed class ComboX2() : PippiCard(2, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy)
{
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromPower<BpmPower>()];

    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new PeakDamageVar(18, 6), new DynamicVar("Combo", 40)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await PippiCardAttacks.AttackTarget(choiceContext, this, cardPlay, 6);
        if (PippiBalance.FirstResolution(cardPlay))
            await GainBpm(choiceContext, 20 - CurrentBpm % 20);
        await PippiCardAttacks.Create(this, cardPlay, 6).TargetingAllOpponents(CombatState!).Execute(choiceContext);
        if (PippiBalance.FirstResolution(cardPlay))
            await GainCombo(choiceContext, cardPlay, DynamicVars["Combo"].IntValue);
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(6);
        DynamicVars["Combo"].UpgradeValueBy(20);
    }
}
