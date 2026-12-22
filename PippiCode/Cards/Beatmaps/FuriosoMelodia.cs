using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using Pippi.PippiCode.Character;
using Pippi.PippiCode.Powers;

namespace Pippi.PippiCode.Cards;

public sealed class FuriosoMelodia() : BeatmapCard(3, CardType.Skill, CardRarity.Rare, TargetType.Self)
{
    private CardModel? _pendingReplay;
    protected override IEnumerable<CardKeyword> AdditionalKeywords => [Delete];
    protected override IEnumerable<DynamicVar> StandardVars => [new CardsVar(6), new DynamicVar("Plays", 3)];

    protected override async Task PlayBeatmap(PlayerChoiceContext context, CardPlay play)
    {
        await CardPileCmd.Draw(context, DynamicVars.Cards.BaseValue, Owner);
        if (CombatManager.Instance.IsOverOrEnding || Owner.Creature.IsDead)
            return;
        var prompt = SelectionScreenPrompt;
        if (Light)
        {
            prompt = new LocString("cards", Id.Entry + ".lightSelectionScreenPrompt");
            DynamicVars.AddTo(prompt);
        }
        var cards = await CardSelectCmd.FromHand(context, Owner, new CardSelectorPrefs(prompt, 1),
            card => card != this && !card.Keywords.Contains(CardKeyword.Unplayable) &&
                Hook.ShouldPlay(CombatState!, card, out _, AutoPlayType.Default), this);
        if (cards.FirstOrDefault() is not { } chosen || chosen.Pile?.Type != PileType.Hand)
            return;
        using var queue = RareAutoQueue.Start(play, [chosen], 1);
        if (queue is null)
            return;

        PippiSkillDisplay.Confirm(this);
        PippiSkillDisplay.MarkEncore(this, chosen);
        _pendingReplay = chosen;
        try
        {
            await queue.Play(chosen, () => PartyReplay.Play(context, chosen, null));
        }
        finally
        {
            _pendingReplay = null;
        }
    }

    // Use the native replay sequence: copies created by the chosen card do not inherit the extra plays.
    public override int ModifyCardPlayCount(CardModel card, Creature? target, int playCount) =>
        card == _pendingReplay ? playCount + DynamicVars["Plays"].IntValue - 1 : playCount;

    public override Task AfterModifyingCardPlayCount(CardModel card)
    {
        if (card == _pendingReplay)
            _pendingReplay = null;
        return Task.CompletedTask;
    }

    protected override void AfterCloned()
    {
        base.AfterCloned();
        _pendingReplay = null;
    }

    protected override void UpgradeStandard() => DynamicVars["Plays"].UpgradeValueBy(1);
}
