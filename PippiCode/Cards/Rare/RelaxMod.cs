using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.Relics;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Runs;
using Pippi.PippiCode.Powers;
using MegaCrit.Sts2.Core.Models;

namespace Pippi.PippiCode.Cards;

public sealed class RelaxMod() : PippiModCard(3, CardType.Skill, TargetType.Self)
{
    protected override IEnumerable<CardKeyword> StandardKeywords => [Delete];
    protected override IEnumerable<DynamicVar> StandardVars => [new CardsVar(3)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        if (Light)
        {
            await PlayerCmd.GainEnergy(DynamicVars["EnergyGain"].IntValue, Owner);
            await TakeOver(context);
            return;
        }
        int count = DynamicVars.Cards.IntValue;
        var hand = PileType.Hand.GetPile(Owner);
        var cards = hand.Cards.ToArray();
        using var queue = RareAutoQueue.Start(play, cards, count);
        if (queue is null)
            return;
        foreach (var card in cards)
        {
            if (count == 0 || CombatManager.Instance.IsOverOrEnding || Owner.Creature.IsDead)
                break;
            if (card.Pile == hand && await queue.Play(card, () => CardCmd.AutoPlay(context, card, null)))
                count--;
        }
    }

    // Resolve one live hand at a time. A second Relax! in this queue grants its
    // energy but must not recursively start a second queue or overrun the cap.
    private static readonly BaseLib.Utils.SpireField<PlayerCombatState, bool> InTakeover = new(() => false);

    private async Task TakeOver(PlayerChoiceContext context)
    {
        if (Owner.PlayerCombatState is not { } state || InTakeover[state] || CombatState is not { } combat) return;
        int turn = state.TurnNumber;
        InTakeover[state] = true;
        try
        {
            using var selector = RunManager.Instance.CardSelectorStack.PushSelector(Owner, new VakuuCardSelector());
            for (int i = 0; i < WhisperingEarring.maxCardsToPlay; i++)
            {
                if (CombatManager.Instance.IsOverOrEnding || !Owner.Creature.IsAlive ||
                    CombatManager.Instance.IsPlayerReadyToEndTurn(Owner) ||
                    Owner.PlayerCombatState != state || state.TurnNumber != turn) break;
                var next = PileType.Hand.GetPile(Owner).Cards.FirstOrDefault(c => c.CanPlay());
                if (next is null) break;
                var target = next.TargetType switch
                {
                    TargetType.AnyEnemy => combat.HittableEnemies.FirstOrDefault(),
                    TargetType.AnyAlly => Owner.RunState.Rng.CombatTargets.NextItem(
                        combat.Allies.Where(c => c is { IsAlive: true, IsPlayer: true } && c != Owner.Creature)),
                    TargetType.AnyPlayer => Owner.Creature,
                    _ => null
                };
                await next.SpendResources();
                await CardCmd.AutoPlay(context, next, target, AutoPlayType.Default, skipXCapture: true);
            }
        }
        finally
        {
            InTakeover[state] = false;
        }
    }

    protected override void UpgradeStandard() => DynamicVars.Cards.UpgradeValueBy(2);
}
