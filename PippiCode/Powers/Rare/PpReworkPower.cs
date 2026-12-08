using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using Pippi.PippiCode.Character;

namespace Pippi.PippiCode.Powers;

public sealed class PpReworkPower : RareBuff
{
    public override PowerStackType StackType => PowerStackType.Single;
    private int _lastTurn = -1;
    private readonly Dictionary<CardModel, int> _rolledXCosts = new(ReferenceEqualityComparer.Instance);
    internal bool VisualReady => !LightMode.For(Owner.Player) || _lastTurn != Owner.Player?.PlayerCombatState?.TurnNumber;
    internal bool TryGetXCost(CardModel card, out int cost) => _rolledXCosts.TryGetValue(card, out cost);

    public override Task AfterSideTurnEnd(PlayerChoiceContext context, CombatSide side, IEnumerable<Creature> participants)
    {
        if (side == CombatSide.Player && LightMode.For(Owner.Player) && participants.Contains(Owner))
            _rolledXCosts.Clear();
        return Task.CompletedTask;
    }

    public override async Task AfterCardPlayedLate(PlayerChoiceContext context, CardPlay play)
    {
        if (play.Player != Owner.Player || !play.IsLastInSeries || play.Player.PlayerCombatState is not { } state) return;
        bool light = LightMode.For(play.Player);
        if (light)
        {
            if (_lastTurn == state.TurnNumber) return;
            _lastTurn = state.TurnNumber;
            var first = CombatManager.Instance.History.CardPlaysStarted.FirstOrDefault(entry =>
                entry.CardPlay.Player == play.Player && entry.HappenedThisTurn(CombatState));
            if (first != null && first.CardPlay.Card != play.Card) return;
        }
        int raised = 0;
        var rng = play.Player.RunState.Rng.CombatEnergyCosts;
        foreach (var card in state.Hand.Cards.ToArray())
        {
            if (card.Keywords.Contains(CardKeyword.Unplayable)) continue;
            int previous = card.EnergyCost.CostsX ? card.EnergyCost.GetAmountToSpend() :
                card.EnergyCost.GetWithModifiers(CostModifiers.All);
            int cost = rng.NextInt(3);
            if (card.EnergyCost.CostsX)
            {
                _rolledXCosts[card] = cost;
                card.InvokeEnergyCostChanged();
            }
            else if (light) card.EnergyCost.SetThisTurn(cost);
            else card.EnergyCost.SetThisCombat(cost);
            int current = card.EnergyCost.CostsX ? card.EnergyCost.GetAmountToSpend() :
                card.EnergyCost.GetWithModifiers(CostModifiers.All);
            if (current > previous) raised++;
            PippiPowerDisplay.CostRework(card);
        }
        PippiPowerDisplay.Signal(Owner, PowerStyle.PpRework);
        if (raised > 0) await CardPileCmd.Draw(context, light ? raised : 1, play.Player);
    }
}
