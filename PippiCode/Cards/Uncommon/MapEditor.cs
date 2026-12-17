using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using Pippi.PippiCode.Character;

namespace Pippi.PippiCode.Cards;

public sealed class MapEditor() : PippiCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    public override bool GainsBlock => true;
    protected override IEnumerable<CardKeyword> StandardKeywords => [CardKeyword.Exhaust];
    protected override IEnumerable<DynamicVar> StandardVars =>
        [new GrowthBlockVar(10), new DynamicVar("Edits", 2)];

    protected override Task OnPlay(PlayerChoiceContext context, CardPlay play) =>
        Light ? Character.ChartRules.For(play.Player).Play(context, play) : PlayStandard(context, play);

    private async Task PlayStandard(PlayerChoiceContext context, CardPlay play)
    {
        await PippiBalance.GainGrowthBlock(context, play, DynamicVars.Block.BaseValue);
        if (!PippiBalance.IsManual(play)) return;

        // Upgrade only the live hand instance. Never dereference DeckVersion
        // or OriginalCard: permanent upgrades are reserved for other effects.
        bool Eligible(CardModel card) => card != this && card.Owner == Owner &&
            card.Pile?.Type == PileType.Hand && card.IsUpgradable;
        int limit = DynamicVars["Edits"].IntValue;
        var selected = (await CardSelectCmd.FromHand(context, Owner,
            new CardSelectorPrefs(SelectionScreenPrompt, 0, limit), Eligible, this)).ToArray();
        foreach (var card in selected)
        {
            if (!Eligible(card)) continue;
            CardCmd.Upgrade(card);
            card.GiveSingleTurnRetain();
            PippiSkillDisplay.MarkRetained(this, card);
        }
        PippiSkillDisplay.Confirm(this, selected.Length);
    }

    protected override void UpgradeStandard()
    {
        DynamicVars.Block.UpgradeValueBy(4);
        DynamicVars["Edits"].UpgradeValueBy(1);
    }
}
