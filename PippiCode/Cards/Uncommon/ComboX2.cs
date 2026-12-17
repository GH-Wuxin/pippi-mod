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
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        Light ? [HoverTipFactory.FromPower<ComboPower>()] : [HoverTipFactory.FromPower<BpmPower>()];

    protected override IEnumerable<DynamicVar> StandardVars =>
        [new DamageVar(18, ValueProp.Move), new DynamicVar("Combo", 60), new DynamicVar("Bpm", 20)];

    protected override Task OnPlay(PlayerChoiceContext context, CardPlay play) =>
        Light ? Character.ChartRules.For(play.Player).Play(context, play) : PlayStandard(context, play);

    private async Task PlayStandard(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await AttackTarget(choiceContext, cardPlay);
        if (CombatState?.HittableEnemies.Any() == true)
        {
            var splash = Light ? DamageCmd.Attack(DynamicVars["Splash"].BaseValue).FromCard(this, cardPlay)
                .WithPippiHitEffect() : CreateAttack(cardPlay);
            await splash.TargetingAllOpponents(CombatState).ExecutePresented(choiceContext, this, phase: 1);
        }
        await GainCombo(choiceContext, cardPlay, DynamicVars["Combo"].IntValue);
        int beforeBpm = CurrentBpm;
        await GainBpm(choiceContext, DynamicVars["Bpm"].IntValue);
        if (CurrentBpm > beforeBpm)
            PippiCombatAnimations.FlashComboTempo(Owner.Creature);
    }

    protected override void UpgradeStandard()
    {
        DynamicVars.Damage.UpgradeValueBy(6);
    }
}
