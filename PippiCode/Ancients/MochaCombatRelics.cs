using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands.Builders;
using MegaCrit.Sts2.Core.Hooks;
using HarmonyLib;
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
        if (Revised)
        {
            await ChartRules.For(Owner).ResolveAlternation(context, play);
            return;
        }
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
        if (Revised || play.Player != Owner || !CombatManager.Instance.IsInProgress || Owner.Creature.IsDead)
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
    public override bool ShowCounter => IsMutable && !Revised && CombatManager.Instance.IsInProgress;
    public override int DisplayAmount => _beats;

    public override Task BeforeCombatStart()
    {
        _beats = 0;
        InvokeDisplayAmountChanged();
        return Task.CompletedTask;
    }

    public override async Task AfterCardPlayed(PlayerChoiceContext context, CardPlay play)
    {
        bool repeat = !Light && Owner.Character is Character.Pippi;
        if (play.Player != Owner || !CombatManager.Instance.IsInProgress || Owner.Creature.IsDead ||
            Revised || !IsBeat(play.Card.Type) || (!repeat && _beats == 3))
            return;
        _beats++;
        InvokeDisplayAmountChanged();
        if (_beats != 3)
            return;

        if (repeat)
        {
            _beats = 0;
            InvokeDisplayAmountChanged();
        }
        Flash();
        await PlayerCmd.GainEnergy(Light ? 2 : 4, Owner);
        await CardPileCmd.Draw(context, Light ? 3 : 4, Owner);
    }
}

public sealed class Kiai : MochaRelic
{
    public override bool HasUponPickupEffect => !Revised;
    private int _count;
    public override bool ShowCounter => Revised && CombatManager.Instance.IsInProgress;
    public override int DisplayAmount => _count;

    public override Task BeforeCombatStart()
    {
        _count = 0;
        InvokeDisplayAmountChanged();
        return Task.CompletedTask;
    }

    internal Task Changed()
    {
        _count = (_count + 1) % 5;
        InvokeDisplayAmountChanged();
        if (_count != 0) return Task.CompletedTask;
        Flash();
        return PlayerCmd.GainEnergy(1,Owner);
    }

    internal override bool CanOffer(Player player) => LightHandLimit.Enabled(player) || player.Creature.MaxHp > (LightMode.For(player) ? 5 : 8);

    public override Task AfterObtained() =>
        Revised ? Task.CompletedTask : CreatureCmd.LoseMaxHp(new ThrowingPlayerChoiceContext(), Owner.Creature, Light ? 5 : 8, null);

    public override Task BeforeHandDraw(Player player, PlayerChoiceContext context, ICombatState combatState)
    {
        if (Revised || player != Owner || Turn != 2)
            return Task.CompletedTask;
        Flash();
        return PlayerCmd.GainEnergy(Light ? 1 : 2, Owner);
    }

    public override decimal ModifyDamageMultiplicative(Creature? target, decimal amount, ValueProp props,
        Creature? dealer, CardModel? cardSource, CardPlay? cardPlay) =>
        !Revised && Turn == 2 && dealer == Owner.Creature && cardSource?.Type == CardType.Attack && props.IsPoweredAttack()
            ? (Light ? 1.25m : 1.50m) : 1m;
}

public sealed class TwinSticks : MochaRelic
{
    public override decimal ModifyMaxEnergy(Player player, decimal energy) =>
        !Revised && player == Owner ? energy + (Light ? 1 : 2) : energy;

    private int _boosted = -1;
    public override Task BeforeCombatStart() { _boosted = -1; return Task.CompletedTask; }
    internal bool CanBoost(CardModel card, int hits) => hits == 1 && card.Type == CardType.Attack &&
        card is not Cards.SideToSide && !IsMelted && Revised && _boosted != Turn;

    // The normal modifier receives a running hit count, which may already
    // include DT. Check the native, unmodified count without consuming DT.
    [HarmonyPatch(typeof(Hook), nameof(Hook.ModifyAttackHitCount))]
    private static class ExtraBeat
    {
        private static void Postfix(AttackCommand attackCommand, int originalHitCount, ref decimal __result)
        {
            if (attackCommand.CardPlay is not { } play || play.Player.GetRelic<TwinSticks>() is not { } sticks ||
                !sticks.CanBoost(play.Card, originalHitCount)) return;
            sticks._boosted = sticks.Turn;
            __result++;
            sticks.Flash();
            ChartRules.For(play.Player).RefreshLightPreviews(refreshAttackBonus: true);
        }
    }
}
