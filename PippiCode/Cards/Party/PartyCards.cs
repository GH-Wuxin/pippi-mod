using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;
using Pippi.PippiCode.Character;
using Pippi.PippiCode.Powers;

namespace Pippi.PippiCode.Cards;

public abstract class PartyCard(int cost, CardType type, CardRarity rarity, TargetType target)
    : PippiCard(cost, type, rarity, target)
{
    public override CardMultiplayerConstraint MultiplayerConstraint => CardMultiplayerConstraint.MultiplayerOnly;
}

public sealed class HostRotate() : PartyCard(0, CardType.Skill, CardRarity.Uncommon, TargetType.AnyAlly)
{
    protected override IEnumerable<DynamicVar> StandardVars => [new CardsVar(4)];
    protected override void UpgradeStandard() => DynamicVars.Cards.UpgradeValueBy(2);

    // The native wrapper moves the original card once, after draws and all replays.
    protected override CardLocation GetResultLocationForCardPlay()
    {
        var result = base.GetResultLocationForCardPlay();
        return result.pileType == PileType.Discard && CurrentTarget?.Player is { } next
            ? new CardLocation(next, PileType.Discard, CardPilePosition.Bottom) : result;
    }

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        if (play.Target?.Player is not { } next) return;
        int energy = Owner.PlayerCombatState!.Energy;
        if (energy > 0)
        {
            await PlayerCmd.LoseEnergy(energy, Owner);
            await PlayerCmd.GainEnergy(energy, next);
        }
        await CardPileCmd.Draw(context, DynamicVars.Cards.IntValue, next);
    }
}

public sealed class Spectate() : PartyCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.AnyAlly)
{
    protected override IEnumerable<DynamicVar> StandardVars =>
        [new DynamicVar("Combo", 25), new DynamicVar("Guard", 4)];
    protected override void UpgradeStandard() => DynamicVars["Guard"].UpgradeValueBy(2);
    protected override Task OnPlay(PlayerChoiceContext context, CardPlay play) =>
        PowerCmd.Apply<SpectatePower>(context, play.Target!, DynamicVars[Light ? "Combo" : "Guard"].BaseValue, Owner.Creature, this);
}

public sealed class Mutual() : PartyCard(1, CardType.Power, CardRarity.Uncommon, TargetType.AnyAlly)
{
    protected override IEnumerable<DynamicVar> StandardVars => [new DynamicVar("Guard", 6)];
    protected override void UpgradeStandard() => DynamicVars["Guard"].UpgradeValueBy(3);
    protected override Task OnPlay(PlayerChoiceContext context, CardPlay play) =>
        PowerCmd.Apply<MutualPower>(context, play.Target!, DynamicVars["Guard"].BaseValue, Owner.Creature, this);
}

public sealed class Multiplayer() : PartyCard(2, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> StandardVars => [new DamageVar(30, ValueProp.Move)];
    protected override void UpgradeStandard() => DynamicVars.Damage.UpgradeValueBy(10);

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        if (CombatState is not { } combat || play.Target is not { } target) return;
        int seat = 0;
        foreach (var player in combat.Players.ToArray())
        {
            int color = seat++;
            if (!target.IsHittable || CombatManager.Instance.IsOverOrEnding) break;
            if (player.Creature.IsDead) continue;
            // A strike has its own dealer, but is not a second play or an extra HD slot.
            var source = player == Owner ? this : CreateDupe(player);
            try
            {
                PartyVisuals.Hit(player.Creature, target, color);
                var attack = DamageCmd.Attack(DynamicVars.Damage.BaseValue).FromCard(source, player == Owner ? play : null)
                    .Targeting(target).WithNoAttackerAnim().WithWaitBeforeHit(.06f, .12f).WithPippiHitEffect();
                await attack.Execute(context);
            }
            finally
            {
                if (source != this && combat.ContainsCard(source)) combat.RemoveCard(source);
            }
        }
    }
}

public sealed class TagCoOp() : PartyCard(3, CardType.Power, CardRarity.Rare, TargetType.Self)
{
    protected override void UpgradeStandard() => EnergyCost.UpgradeBy(-1);
    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        if (CombatState is not { } combat) return;
        await PowerCmd.Apply<TagCoOpPower>(context, Owner.Creature, 1, Owner.Creature, this);
        PartyRelay.Start(combat, Owner);
    }
}

public sealed class Ready() : PartyCard(2, CardType.Power, CardRarity.Rare, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> StandardVars => [new DynamicVar("Guard", 20), new CardsVar(2)];
    protected override void UpgradeStandard() => DynamicVars["Guard"].UpgradeValueBy(10);
    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        await PowerCmd.Apply<ReadyPower>(context, Owner.Creature, DynamicVars["Guard"].BaseValue, Owner.Creature, this);
        if (CombatState != null) PartyVisuals.Attach(CombatState);
    }
}

public sealed class Collab() : PartyCard(3, CardType.Skill, CardRarity.Rare, TargetType.Self)
{
    protected override IEnumerable<CardKeyword> StandardKeywords => [CardKeyword.Exhaust];
    protected override IEnumerable<DynamicVar> StandardVars => [new DynamicVar("Plays", 2)];
    protected override void UpgradeStandard() => EnergyCost.UpgradeBy(-1);
    protected override Task OnPlay(PlayerChoiceContext context, CardPlay play) =>
        PartyReplay.Collaborate(context, CombatState!, DynamicVars["Plays"].IntValue);
}
