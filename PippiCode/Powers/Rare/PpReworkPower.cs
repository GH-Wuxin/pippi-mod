using BaseLib.Hooks;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Nodes.Cards;
using MegaCrit.Sts2.Core.Models;
using Pippi.PippiCode.Character;

namespace Pippi.PippiCode.Powers;

public sealed class PpReworkPower : InstancedPippiPower, IMaxHandSizeModifier
{
    internal CardPlay? ActivatingPlay { get; set; }
    public int ModifyMaxHandSize(Player player, int currentMaxHandSize) =>
        player == Owner.Player ? Math.Max(currentMaxHandSize, Amount >= 4 ? 25 : 20) : currentMaxHandSize;

    internal void RerollHand()
    {
        foreach (var card in Owner.Player!.PlayerCombatState!.Hand.Cards.Where(CanReroll))
            Reroll(card);
    }

    internal static bool CanReroll(CardModel card) => card.EnergyCost.Canonical >= 0;

    internal static void Reroll(CardModel card)
    {
        int roll = card.Owner.RunState.Rng.CombatEnergyCosts.NextInt(4);
        if (card.EnergyCost.CostsX && PippiFight.For(card.Owner.Creature) is { } fight)
            fight.ReworkXCosts[card] = roll;
        else
            card.EnergyCost.SetThisCombat(roll);
        card.InvokeEnergyCostChanged();
        NCard.FindOnTable(card)?.PlayRandomizeCostAnim();
    }

    public override async Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (cardPlay.Player != Owner.Player || !cardPlay.IsFirstInSeries)
            return;
        if (cardPlay == ActivatingPlay)
        {
            ActivatingPlay = null;
            return;
        }
        await CardPileCmd.Draw(choiceContext, 1m, cardPlay.Player);
        RerollHand();
    }

    public override Task AfterEnergyReset(Player player) =>
        player == Owner.Player ? PlayerCmd.GainEnergy(Amount, player) : Task.CompletedTask;
}
