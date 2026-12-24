using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Commands.Builders;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;
using Pippi.PippiCode.Character;

namespace Pippi.PippiCode.Powers;

public sealed class SpectatePower : InstancedPippiPower
{
    public override async Task AfterAttack(PlayerChoiceContext context, AttackCommand command)
    {
        if (command.Attacker != Owner || Applier is not { IsAlive: true } watcher || Owner.IsDead) return;
        int hits = command.Results.SelectMany(group => group).Count(hit => hit.OriginalTarget.Side != Owner.Side);
        if (hits == 0) return;
        Flash();
        if (watcher.GetPower<ComboPower>() is { } combo)
            await combo.GainCombo(context, hits * Amount);
    }

    public override Task AfterSideTurnEnd(PlayerChoiceContext context, CombatSide side, IEnumerable<Creature> participants) =>
        side == CombatSide.Player ? PowerCmd.Remove(this) : Task.CompletedTask;
}

public sealed class MutualPower : InstancedPippiPower
{
    public override async Task AfterCardPlayed(PlayerChoiceContext context, CardPlay play)
    {
        if (play.Card.Type != CardType.Attack || Applier is not { IsAlive: true } partner || Owner.IsDead) return;
        bool own = play.Player.Creature == Owner;
        if (!own && play.Player.Creature != partner) return;
        if (LightMode.For(Owner.Player) && !ChartRules.For(play.Player).Info(play).FirstAttack && CombatManager.Instance.History.CardPlaysStarted.Any(entry =>
            entry.CardPlay != play && entry.CardPlay.Player == play.Player &&
            entry.CardPlay.Card.Type == CardType.Attack && entry.HappenedThisTurn(CombatState))) return;
        Flash();
        await CreatureCmd.GainBlock(own ? partner : Owner, Amount, ValueProp.Unpowered, null);
    }
}

public sealed class TagCoOpPower : PippiPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Single;
    public override bool ShouldPowerBeRemovedAfterOwnerDeath() => false;

    public override Task AfterRemoved(Creature oldOwner)
    {
        if (oldOwner.CombatState is { } combat && oldOwner.Player is { } player)
            PartyRelay.Stop(combat, player);
        return Task.CompletedTask;
    }
}

public sealed class ReadyPower : InstancedPippiPower
{
    internal static bool AllReady(ICombatState combat) =>
        combat.Players.Where(p => p.Creature.IsAlive).All(p => p.PlayerCombatState?.Energy == 0);

    public override async Task BeforeSideTurnEndVeryEarly(PlayerChoiceContext context, CombatSide side, IEnumerable<Creature> participants)
    {
        if (side != CombatSide.Player || Owner.IsDead || !AllReady(CombatState)) return;
        Flash();
        PartyVisuals.Confirmed(CombatState);
        foreach (var player in CombatState.Players.Where(p => p.Creature.IsAlive).ToArray())
        {
            await CreatureCmd.GainBlock(player.Creature, Amount, ValueProp.Unpowered, null);
            if (LightMode.For(Owner.Player))
                await PowerCmd.Apply<DrawCardsNextTurnPower>(context, player.Creature, 1, Owner, null);
        }
    }
}
