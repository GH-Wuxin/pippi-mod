using BaseLib.Hooks;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using Pippi.PippiCode.Character;
using Pippi.PippiCode.Cards;

namespace Pippi.PippiCode.Powers;

public sealed class PpReworkPower : InstancedPippiPower, IMaxHandSizeModifier
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DynamicVar("MaxHand", 20), new DynamicVar("ChoicesRemaining", 2), new DynamicVar("DrawsRemaining", 6)];

    protected override string SmartDescriptionLocKey
    {
        get
        {
            if (IsMutable && Owner?.Player is { PlayerCombatState: not null } player && Owner.CombatState is not null)
            {
                bool upgraded = Owner.GetPowerInstances(Id).Any(power => power.Amount >= 4);
                var state = RareCombatState.For(player);
                DynamicVars["MaxHand"].BaseValue = upgraded ? 25 : 20;
                DynamicVars["ChoicesRemaining"].BaseValue = state.Remaining(player, "PpReworkCosts", upgraded ? 3 : 2);
                DynamicVars["DrawsRemaining"].BaseValue = state.Remaining(player, "PpReworkDraw", 6);
            }
            return base.SmartDescriptionLocKey;
        }
    }

    public int ModifyMaxHandSize(Player player, int currentMaxHandSize) =>
        player == Owner.Player ? Math.Max(currentMaxHandSize, Amount >= 4 ? 25 : 20) : currentMaxHandSize;

    internal async Task ChooseNextCosts(PlayerChoiceContext choiceContext)
    {
        var player = Owner.Player!;
        if (Owner.IsDead)
            return;
        int limit = Owner.GetPowerInstances(Id).Any(power => power.Amount >= 4) ? 3 : 2;
        var state = RareCombatState.For(player);
        int count = state.Remaining(player, "PpReworkCosts", limit);
        if (count <= 0 || !player.PlayerCombatState!.Hand.Cards.Any(CanChoose))
            return;
        var prefs = new CardSelectorPrefs(new LocString("cards", "PIPPI-PP_REWORK.selectionScreenPrompt"), 0, count)
            { Cancelable = true };
        var cards = await CardSelectCmd.FromHand(choiceContext, player, prefs, CanChoose, this);
        foreach (var card in cards)
        {
            if (!state.SpendTurn(player, "PpReworkCosts", limit))
                break;
            PippiBalance.GrantNextPlayCost(card, player.RunState.Rng.CombatEnergyCosts.NextInt(3));
        }
    }

    private static bool CanChoose(CardModel card) =>
        card.EnergyCost.Canonical >= 0 && !card.Keywords.Contains(CardKeyword.Unplayable);

    public override Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player) =>
        player == Owner.Player ? ChooseNextCosts(choiceContext) : Task.CompletedTask;

    public override async Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (cardPlay.Player != Owner.Player || !PippiBalance.IsManual(cardPlay) || cardPlay.Card is PpRework)
            return;
        if (!RareCombatState.For(cardPlay.Player).SpendTurn(cardPlay.Player, "PpReworkDraw", 6, cardPlay))
            return;
        await CardPileCmd.Draw(choiceContext, 1m, cardPlay.Player);
    }

    public override Task AfterEnergyReset(Player player) =>
        player == Owner.Player ? PlayerCmd.GainEnergy(Amount, player) : Task.CompletedTask;
}
