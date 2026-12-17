using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;
using Pippi.PippiCode.Character;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using Pippi.PippiCode.Powers;

namespace Pippi.PippiCode.Cards;

public sealed class Miss() : PippiCard(0, CardType.Skill, CardRarity.Common, TargetType.Self)
{
    protected override bool IsPlayable => Owner.PlayerCombatState?.Hand.Cards.Any(card => card != this) == true ||
        (Light && IsUpgraded && PileType.Discard.GetPile(Owner).Cards.Count > 0);

    public override bool ShouldPlay(CardModel card, AutoPlayType autoPlayType) => card != this || IsPlayable;

    protected override IEnumerable<DynamicVar> StandardVars => [new DynamicVar("Bpm", 30), new CardsVar(2)];
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromPower<BpmPower>()];

    protected override Task OnPlay(PlayerChoiceContext context, CardPlay play) =>
        Light ? Character.ChartRules.For(play.Player).Play(context, play) : PlayStandard(context, play);

    private async Task PlayStandard(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var prefs = new CardSelectorPrefs(CardSelectorPrefs.ExhaustSelectionPrompt, 1);
        if (await ExhaustFromHand(choiceContext, prefs, static card => PippiSkillDisplay.TrackExhaust(card, SkillStyle.Miss)) == 0)
            return;
        await GainBpm(choiceContext, DynamicVars["Bpm"].IntValue);
        if (Light)
        {
            int before = Owner.PlayerCombatState?.Energy ?? 0;
            await PlayerCmd.GainEnergy(1, Owner);
            if (Owner.PlayerCombatState?.Energy > before)
                PippiSkillDisplay.ConfirmEnergy(this);
        }
        else await CardPileCmd.Draw(choiceContext, DynamicVars.Cards.BaseValue, Owner);
    }

    protected override void UpgradeStandard()
    {
        DynamicVars["Bpm"].UpgradeValueBy(10);
        DynamicVars.Cards.UpgradeValueBy(1);
    }
}
