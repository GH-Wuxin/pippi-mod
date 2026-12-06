using Godot;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Combat;
using Pippi.PippiCode.Character;
using Pippi.PippiCode.Powers;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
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
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.FromPower<VulnerablePower>(), HoverTipFactory.FromPower<WeakPower>()];
    protected override IEnumerable<DynamicVar> StandardVars =>
        [new PeakDamageVar(40, 10), new DynamicVar("Turns", 2), new DynamicVar("Charge", 40)];

    private int _heldEnds;
    private int DamagePerTurn => DynamicVars["Charge"].IntValue;
    // Keep the real number of retained turns for a mid-hand downgrade. Light
    // caps both damage and the ring at the same point as the debuffs.
    private int Charge => Light ? Math.Min(_heldEnds, DynamicVars["Turns"].IntValue) : _heldEnds;
    internal int HeldDamage => Charge * DamagePerTurn;

    public override Task AfterAutoPostPlayPhaseEntered(PlayerChoiceContext choiceContext, Player player)
    {
        if (player == Owner && Pile?.Type == PileType.Hand && _heldEnds < 3)
        {
            int before = HeldDamage;
            _heldEnds++;
            int gain = HeldDamage - before;
            if (gain != 0) DynamicVars.Damage.BaseValue += gain;
        }
        return Task.CompletedTask;
    }

    // Keep the held charge through resolution, including any repeats of the same play.
    public override Task AfterCardChangedPiles(CardModel card, PileType oldPileType, AbstractModel? clonedBy)
    {
        if (card == this && (oldPileType == PileType.Play || (oldPileType == PileType.Hand && Pile?.Type != PileType.Play)))
            ResetCharge();
        return Task.CompletedTask;
    }

    protected override void AfterCloned()
    {
        base.AfterCloned();
        ResetCharge();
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
        if (Charge >= DynamicVars["Turns"].IntValue)
        {
            await PowerCmd.Apply<WeakPower>(choiceContext, target, 1, Owner.Creature, this);
            await PowerCmd.Apply<VulnerablePower>(choiceContext, target, 1, Owner.Creature, this);
        }

        const string hit = "vfx/pippi_approach_hit";
        using var motion = PippiSignatureAttack.Begin(Owner.Creature, SignatureAttack.Approach,
            hit, [target], phase: Charge);
        var attack = PippiCardAttacks.Create(this, cardPlay, 10, hitEffect: hit)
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
        ring.Set("charge", Charge);
        ring.Set("threshold", DynamicVars["Turns"].IntValue);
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
