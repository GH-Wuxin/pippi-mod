using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;
using Pippi.PippiCode.Character;

namespace Pippi.PippiCode.Ancients;

public sealed class DonKat : MochaRelic
{
    private int _turn;
    private CardType? _first;
    private bool _triggered;

    public override Task BeforeCombatStart()
    {
        _turn = -1;
        return Task.CompletedTask;
    }

    public override async Task AfterCardPlayed(PlayerChoiceContext context, CardPlay play)
    {
        if (play.Player != Owner || !CombatManager.Instance.IsInProgress || Owner.Creature.IsDead || !IsBeat(play.Card.Type))
            return;
        if (Turn != _turn)
        {
            _turn = Turn;
            _first = null;
            _triggered = false;
        }
        if (_triggered)
            return;
        _first ??= play.Card.Type;
        if (_first == play.Card.Type)
            return;

        _triggered = true;
        Flash();
        await CardPileCmd.Draw(context, Light ? 1 : 2, Owner);
        if (Light)
            await CreatureCmd.GainBlock(Owner.Creature, 10, ValueProp.Unpowered, null);
        else
            await PlayerCmd.GainEnergy(1, Owner);
    }
}

public sealed class BigNote : MochaRelic
{
    private int _turn;
    private CardType? _previous;
    private bool _triggered;
    private bool _artifactGranted;

    public override Task BeforeCombatStart()
    {
        _turn = -1;
        _artifactGranted = false;
        return Task.CompletedTask;
    }

    public override async Task AfterCardPlayed(PlayerChoiceContext context, CardPlay play)
    {
        if (play.Player != Owner || !CombatManager.Instance.IsInProgress || Owner.Creature.IsDead)
            return;
        if (Turn != _turn)
        {
            _turn = Turn;
            _previous = null;
            _triggered = false;
        }
        var type = play.Card.Type;
        bool match = IsBeat(type) && _previous == type;
        _previous = type;
        if (_triggered || !match)
            return;

        _triggered = true;
        Flash();
        int amount = Light ? 8 : 20;
        if (type == CardType.Skill)
        {
            bool artifact = !Light || !_artifactGranted;
            _artifactGranted = true;
            await CreatureCmd.GainBlock(Owner.Creature, amount, ValueProp.Unpowered, null);
            if (artifact)
                await PowerCmd.Apply<ArtifactPower>(context, Owner.Creature, 1, Owner.Creature, null);
            return;
        }

        var enemies = Owner.Creature.CombatState!.HittableEnemies.ToArray();
        await CreatureCmd.Damage(context, enemies, amount, ValueProp.Unpowered, Owner.Creature, null, null);
        foreach (var enemy in enemies.Where(enemy => enemy.IsAlive))
            await PowerCmd.Apply<VulnerablePower>(context, enemy, 1, Owner.Creature, null);
    }
}

public sealed class DrumRoll : MochaRelic
{
    private int _beats;
    public override bool ShowCounter => IsMutable && CombatManager.Instance.IsInProgress;
    public override int DisplayAmount => _beats;

    public override Task BeforeCombatStart()
    {
        _beats = 0;
        InvokeDisplayAmountChanged();
        return Task.CompletedTask;
    }

    public override async Task AfterCardPlayed(PlayerChoiceContext context, CardPlay play)
    {
        if (play.Player != Owner || !CombatManager.Instance.IsInProgress || Owner.Creature.IsDead ||
            !IsBeat(play.Card.Type) || _beats == 3)
            return;
        _beats++;
        InvokeDisplayAmountChanged();
        if (_beats != 3)
            return;

        Flash();
        await PlayerCmd.GainEnergy(Light ? 1 : 4, Owner);
        await CardPileCmd.Draw(context, Light ? 2 : 4, Owner);
    }
}

public sealed class Kiai : MochaRelic
{
    public override bool HasUponPickupEffect => true;
    internal override bool CanOffer(Player player) => player.Creature.MaxHp > (LightMode.For(player) ? 5 : 8);

    public override Task AfterObtained() =>
        CreatureCmd.LoseMaxHp(new ThrowingPlayerChoiceContext(), Owner.Creature, Light ? 5 : 8, null);

    public override Task BeforeHandDraw(Player player, PlayerChoiceContext context, ICombatState combatState)
    {
        if (player != Owner || Turn != 2)
            return Task.CompletedTask;
        Flash();
        return PlayerCmd.GainEnergy(Light ? 1 : 2, Owner);
    }

    public override decimal ModifyDamageMultiplicative(Creature? target, decimal amount, ValueProp props,
        Creature? dealer, CardModel? cardSource, CardPlay? cardPlay) =>
        Turn == 2 && dealer == Owner.Creature && cardSource?.Type == CardType.Attack && props.IsPoweredAttack()
            ? (Light ? 1.25m : 1.50m) : 1m;
}

public sealed class TwinSticks : MochaRelic
{
    public override decimal ModifyMaxEnergy(Player player, decimal energy) =>
        player == Owner ? energy + (Light ? 1 : 2) : energy;
}
