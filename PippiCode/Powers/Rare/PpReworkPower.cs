using MegaCrit.Sts2.Core.Entities.Powers;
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

public sealed class PpReworkPower : RareBuff
{
    public override PowerStackType StackType => PowerStackType.Single;
    internal int LightPicks { get; set; }
    private int _lastLightTurn = -1;
    private readonly HashSet<CardModel> _fixed = new(ReferenceEqualityComparer.Instance);
    private readonly Dictionary<CardModel, int> _rolledXCosts = new(ReferenceEqualityComparer.Instance);
    internal bool VisualReady => !LightMode.For(Owner.Player) ||
        _lastLightTurn != Owner.Player?.PlayerCombatState?.TurnNumber;

    internal bool IsFixedCost(CardModel card) => _fixed.Contains(card);

    internal bool TryGetXCost(CardModel card, out int cost) => _rolledXCosts.TryGetValue(card, out cost);

    internal async Task ChooseFixedCosts(PlayerChoiceContext context)
    {
        var player = Owner.Player!;
        var prefs = new CardSelectorPrefs(new LocString("cards", "PIPPI-PP_REWORK.selectionScreenPrompt"), 0, 3)
            { Cancelable = true };
        var cards = await CardSelectCmd.FromHand(context, player, prefs, card => CanReroll(card) && !_fixed.Contains(card), this);
        foreach (var card in cards)
        {
            _fixed.Add(card);
            card.InvokeEnergyCostChanged();
        }
    }

    private static bool CanReroll(CardModel card) =>
        !card.Keywords.Contains(CardKeyword.Unplayable);

    public override async Task AfterCardPlayed(PlayerChoiceContext context, CardPlay play)
    {
        if (play.Player != Owner.Player || play.Player.PlayerCombatState is not { } combat) return;
        if (LightMode.For(play.Player))
        {
            if (!PippiBalance.IsManual(play) || _lastLightTurn == combat.TurnNumber) return;
            _lastLightTurn = combat.TurnNumber;
            PippiPowerDisplay.Refresh(Owner);
            var prefs = new CardSelectorPrefs(new LocString("cards","PIPPI-PP_REWORK.lightPrompt"), 0, Math.Max(2, LightPicks)) { Cancelable = true };
            var selected = await CardSelectCmd.FromHand(context, play.Player, prefs, c => c != play.Card && CanReroll(c), play.Card);
            bool changed = false;
            foreach (var card in selected)
            {
                PippiBalance.GrantNextPlayCost(card, play.Player.RunState.Rng.CombatEnergyCosts.NextInt(3));
                PippiPowerDisplay.CostRework(card);
                changed = true;
            }
            if (changed)
                PippiPowerDisplay.Signal(Owner, PowerStyle.PpRework);
            return;
        }
        if (!play.IsLastInSeries) return;
        var rng = play.Player.RunState.Rng.CombatEnergyCosts;
        bool rerolled = false;
        foreach (var card in combat.Hand.Cards.ToArray())
        {
            if (!CanReroll(card) || _fixed.Contains(card))
                continue;
            int cost = rng.NextInt(3);
            if (card.EnergyCost.CostsX)
            {
                _rolledXCosts[card] = cost;
                card.InvokeEnergyCostChanged();
            }
            else
                card.EnergyCost.SetThisCombat(cost, reduceOnly: false);
            PippiPowerDisplay.CostRework(card);
            rerolled = true;
        }
        if (rerolled)
            PippiPowerDisplay.Signal(Owner, PowerStyle.PpRework);
    }
}
