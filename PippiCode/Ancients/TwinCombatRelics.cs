using MegaCrit.Sts2.Core.Combat;
using Pippi.PippiCode.Character;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Commands.Builders;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Cards;
using MegaCrit.Sts2.Core.ValueProps;

namespace Pippi.PippiCode.Ancients;

public sealed class MagneticSwitch : TwinRelic
{
    private int _boostedTurn;
    private CardPlay? _boostedPlay;

    public override Task BeforeCombatStart()
    {
        _boostedTurn = -1;
        _boostedPlay = null;
        return Task.CompletedTask;
    }

    public override Task BeforeCardPlayed(CardPlay play)
    {
        if (!Revised && Light && play.Player == Owner && play.Card.Type == CardType.Attack && _boostedTurn != Turn)
        {
            _boostedTurn = Turn;
            _boostedPlay = play;
            Flash();
        }
        return Task.CompletedTask;
    }

    public override decimal ModifyDamageAdditive(Creature? target, decimal amount, ValueProp props,
        Creature? dealer, CardModel? cardSource, CardPlay? cardPlay)
    {
        if (Revised || !Light || dealer != Owner.Creature || cardSource?.Type != CardType.Attack || target?.Side == dealer.Side)
            return 0;

        if (_boostedPlay is { } boosted && ReferenceEquals(boosted.Card, cardSource) &&
            (cardPlay is null || ReferenceEquals(boosted, cardPlay)))
            return 2;

        return cardPlay is null && _boostedTurn != Turn ? 2 : 0;
    }

    public override async Task AfterCardPlayed(PlayerChoiceContext context, CardPlay play)
    {
        if (!ReferenceEquals(_boostedPlay, play))
            return;
        _boostedPlay = null;
        await GainCombo(context, 20, play.Card);
    }

    public override async Task AfterPlayerTurnStart(PlayerChoiceContext context, Player player)
    {
        if (Light || player != Owner || Turn != 1 || PileType.Hand.GetPile(player).Cards.Count == 0)
            return;
        var picked = (await CardSelectCmd.FromHand(context, player, Choose(1, 1), null, this)).SingleOrDefault();
        if (picked is not null)
        {
            Flash();
            picked.BaseReplayCount++;
        }
    }
}

public sealed class Stacking : TwinRelic
{
    private bool _previousAttack;
    private int _previousTurn;
    private int _triggers;
    private readonly Dictionary<CardPlay,CardModel[]> _matched = [];

    public override Task BeforeCardPlayed(CardPlay play)
    {
        if (Revised && play.Player == Owner && play.Card.Rarity != CardRarity.Basic)
            _matched[play] = PileType.Hand.GetPile(Owner).Cards
                .Where(c => c != play.Card && c.Id == play.Card.Id && !c.EnergyCost.CostsX).ToArray();
        return Task.CompletedTask;
    }

    public override Task BeforeCombatStart()
    {
        _matched.Clear();
        _previousAttack = false;
        _previousTurn = -1;
        _triggers = 0;
        return Task.CompletedTask;
    }

    public override async Task AfterCardPlayed(PlayerChoiceContext context, CardPlay play)
    {
        if (play.Player != Owner || !CombatManager.Instance.IsInProgress || Owner.Creature.IsDead)
            return;

        if (Revised)
        {
            if (!_matched.Remove(play, out var copies)) return;
            bool applied = false;
            foreach (var card in copies.Where(c => c.Owner == Owner && c.Pile?.Type == PileType.Hand))
            {
                card.EnergyCost.SetThisTurn(0);
                applied = true;
            }
            if (applied) Flash();
            return;
        }
        bool attack = play.Card.Type == CardType.Attack;
        if (Light)
        {
            if (_triggers != 0)
                return;
            bool consecutive = attack && _previousAttack && _previousTurn == Turn;
            _previousAttack = attack;
            _previousTurn = Turn;
            if (!consecutive)
                return;
        }
        else if (!attack || _triggers >= 3)
        {
            return;
        }

        _triggers++;
        Flash();
        await CardPileCmd.Draw(context, 1, Owner);
        if (Light)
            await GainCombo(context, 15, play.Card);
        else
            await PlayerCmd.GainEnergy(1, Owner);
    }
}

public sealed class SevenKey : TwinRelic
{
    public override bool IsAllowedAtNeow(Player player) =>
        player.Character is Character.Pippi && base.IsAllowedAtNeow(player);

    public override decimal ModifyHandDraw(Player player, decimal count) =>
        player != Owner ? count : Revised ? count + 2 :
        !Light && Owner.Character is Character.Pippi ? Math.Max(7m, count) : count;

    public override Task BeforeHandDraw(Player player, PlayerChoiceContext context, ICombatState combatState)
    {
        if (Revised || player != Owner || Turn != 1)
            return Task.CompletedTask;
        Flash();
        return GainBpm(context, Light ? 25 : 60);
    }
}

public sealed class JudgmentLine : TwinRelic
{
    private bool _pending;
    private bool _usedInCombat;

    public override Task BeforeCombatStart()
    {
        _pending = false;
        _usedInCombat = false;
        return Task.CompletedTask;
    }

    public override Task AfterAttack(PlayerChoiceContext context, AttackCommand command)
    {
        var creature = Owner.Creature;
        bool normal = !Light && Owner.Character is Character.Pippi;
        if (Revised || normal)
        {
            if (command.Attacker is not { Side: CombatSide.Enemy, IsAlive: true } enemy || creature.IsDead)
                return Task.CompletedTask;
            var parts = command.Results.SelectMany(group => group).Where(hit => hit.OriginalTarget == creature).ToArray();
            if (parts.Length == 0 || parts.Any(hit => hit.Receiver != creature || !hit.WasFullyBlocked)) return Task.CompletedTask;
            long reflected = parts.Sum(hit => (long)hit.BlockedDamage);
            if (reflected <= 0) return Task.CompletedTask;
            if (normal && creature.CombatState?.CurrentSide == CombatSide.Enemy) _pending = true;
            Flash();
            return CreatureCmd.Damage(context, enemy, Math.Min(10_000_000L, reflected), ValueProp.Unpowered, creature, null, null);
        }
        if (command.Attacker?.Side != CombatSide.Enemy || _pending || creature.IsDead ||
            (Light ? _usedInCombat : creature.CombatState?.CurrentSide != CombatSide.Enemy))
            return Task.CompletedTask;

        var hits = command.Results.SelectMany(group => group).Where(hit => hit.OriginalTarget == creature).ToArray();
        if (hits.Length != 0 && hits.All(hit => hit.WasFullyBlocked && hit.Receiver == creature))
            _pending = _usedInCombat = true;
        return Task.CompletedTask;
    }

    public override decimal ModifyHandDraw(Player player, decimal count) =>
        player == Owner && Light && _pending ? count + 1 : count;

    public override async Task BeforeHandDraw(Player player, PlayerChoiceContext context, ICombatState combatState)
    {
        if (player != Owner || !_pending)
            return;
        Flash();
        if (!Light)
            await PlayerCmd.GainEnergy(1, Owner);
        await GainBpm(context, Light ? 15 : 20);
    }

    public override Task AfterPlayerTurnStart(PlayerChoiceContext context, Player player)
    {
        if (player == Owner)
            _pending = false;
        return Task.CompletedTask;
    }
}

public sealed class MechanicalKeyboard : TwinRelic
{
    public override bool HasUponPickupEffect => !Revised;

    public override Task AfterObtained() => Revised ? Task.CompletedTask : Progression.DeckPreview.Add(
        Owner.RunState.CreateCard(ModelDb.Card<Injury>(), Owner));

    private bool BonusTurn => !Revised && (Light ? Turn == 2 : Turn is 1 or 2);

    public override decimal ModifyHandDraw(Player player, decimal count) =>
        player == Owner && BonusTurn ? count + (Light ? 1 : 2) : count;

    public override Task BeforeHandDraw(Player player, PlayerChoiceContext context, ICombatState combatState)
    {
        if (player != Owner || !BonusTurn)
            return Task.CompletedTask;
        Flash();
        return PlayerCmd.GainEnergy(1, Owner);
    }
}
