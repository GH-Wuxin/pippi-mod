using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;
using Pippi.PippiCode.Difficulty;
using Pippi.PippiCode.Character;

namespace Pippi.PippiCode.Powers;

public sealed class BackhandFlickPower : TurnLimitedPippiPower
{
    private CardModel? _pendingFlick;
    internal static CardModel? LastAttack(Player player) =>
        PileType.Discard.GetPile(player).Cards.LastOrDefault(card => card.Type == CardType.Attack);

    internal int VisualRemaining => TriggersThisTurn == 0 ? 1 : 0;

    public override Task BeforeSideTurnStart(PlayerChoiceContext context, CombatSide side,
        IReadOnlyList<Creature> participants, ICombatState combat)
    {
        if (participants.Contains(Owner)) TriggersThisTurn = 0;
        return Task.CompletedTask;
    }

    public override async Task AfterDamageReceived(PlayerChoiceContext context, Creature target, DamageResult result,
        ValueProp props, Creature? dealer, CardModel? cardSource)
    {
        if (target != Owner || Character.LightMode.For(Owner.Player) && dealer?.Side != CombatSide.Enemy || !props.IsPoweredAttack() || !result.WasFullyBlocked || result.BlockedDamage <= 0 ||
            TriggersThisTurn > 0 || Owner.Player is not { } player || Owner.CombatState is not { } combat)
            return;
        TriggersThisTurn++;
        PippiPowerDisplay.Refresh(Owner);
        if (HiddenCombat.Remaining(player) == 0)
            return;
        bool Playable(CardModel card) => !card.Keywords.Contains(CardKeyword.Unplayable) &&
            Hook.ShouldPlay(combat, card, out _, AutoPlayType.Default);
        var attack = LastAttack(player);
        if (Character.LightMode.For(player))
        {
            var choices = PileType.Discard.GetPile(player).Cards.Where(card => card.Type == CardType.Attack && Playable(card)).ToArray();
            if (choices.Length == 0) return;
            attack = choices[player.RunState.Rng.CombatCardGeneration.NextInt(choices.Length)];
        }
        else if (attack == null || !Playable(attack)) return;
        _pendingFlick = attack;
        try
        {
            await CardCmd.AutoPlay(context, attack,
                attack.TargetType == TargetType.AnyEnemy && dealer is { IsHittable: true } && dealer.Side != Owner.Side ? dealer : null);
        }
        finally
        {
            _pendingFlick = null;
        }
    }

    public override Task BeforeCardPlayed(CardPlay play)
    {
        if (_pendingFlick == play.Card)
        {
            _pendingFlick = null;
            Flash();
            PippiPowerDisplay.Signal(Owner, PowerStyle.BackhandFlick);
        }
        return Task.CompletedTask;
    }
}
