using Godot;
using Pippi.PippiCode.Character;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.TestSupport;
using MegaCrit.Sts2.Core.ValueProps;

namespace Pippi.PippiCode.Cards;

public sealed class WaitForApproach() : PippiCard(2, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy)
{
    protected override IEnumerable<CardKeyword> StandardKeywords => [CardKeyword.Retain];
    protected override IEnumerable<DynamicVar> StandardVars =>
        [new DamageVar(40, ValueProp.Move), new DynamicVar("Charge", 40)];

    private int _heldEnds;
    internal int HeldDamage => _heldEnds * DynamicVars["Charge"].IntValue;
    internal void RestoreReplayDamage(int damage)
    {
        DynamicVars.Damage.BaseValue += damage - HeldDamage;
        _heldEnds = damage / DynamicVars["Charge"].IntValue;
    }
    private int RingStage => Math.Min(_heldEnds, 3);

    public override Task AfterFlush(PlayerChoiceContext context, Player player,
        IReadOnlyCollection<CardModel> flushedCards, IReadOnlyCollection<CardModel> retainedCards)
    {
        if (player == Owner && retainedCards.Contains(this))
        {
            int before = HeldDamage;
            _heldEnds++;
            int gain = HeldDamage - before;
            if (gain != 0) DynamicVars.Damage.BaseValue += gain;
        }
        return Task.CompletedTask;
    }

    public override Task AfterCardPlayedLate(PlayerChoiceContext context, CardPlay play)
    {
        if (Light && play.Card == this && play.IsLastInSeries) ResetCharge();
        return Task.CompletedTask;
    }

    private void ResetCharge()
    {
        if (_heldEnds == 0)
            return;
        DynamicVars.Damage.BaseValue -= HeldDamage;
        _heldEnds = 0;
    }

    protected override void AfterDowngraded()
    {
        base.AfterDowngraded();
        DynamicVars.Damage.BaseValue += HeldDamage;
    }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        ArgumentNullException.ThrowIfNull(cardPlay.Target);
        var target = cardPlay.Target;
        const string hit = "vfx/pippi_approach_hit";
        using var motion = PippiSignatureAttack.Begin(Owner.Creature, SignatureAttack.Approach,
            hit, [target], phase: RingStage);
        var attack = CreateAttack(cardPlay, hit)
            .Targeting(target);
        var approach = StartApproach(target);
        void EndApproach()
        {
            if (GodotObject.IsInstanceValid(approach))
                approach!.QueueFree();
            approach = null;
        }
        attack.BeforeDamage(() =>
        {
            EndApproach();
            return Task.CompletedTask;
        });
        try
        {
            await attack.Execute(choiceContext);
        }
        finally
        {
            EndApproach();
        }
    }

    private Node2D? StartApproach(Creature target)
    {
        if (TestMode.IsOn || !target.IsHittable || target.GetCreatureNode() is not { } creature ||
            target.GetVfxContainer() is not { } container)
            return null;

        var ring = GD.Load<PackedScene>("res://scenes/vfx/pippi_approach_prepare.tscn").Instantiate<Node2D>();
        ring.Set("charge", RingStage);
        ring.Set("threshold", 3);
        container.AddChildSafely(ring);
        ring.GlobalPosition = creature.VfxSpawnPosition;
        return ring;
    }

    protected override void UpgradeStandard()
    {
        DynamicVars.Damage.UpgradeValueBy(20 + 20 * _heldEnds);
        DynamicVars["Charge"].UpgradeValueBy(20);
    }
}
