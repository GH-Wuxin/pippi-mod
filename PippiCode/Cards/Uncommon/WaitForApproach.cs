using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;

namespace Pippi.PippiCode.Cards;

public sealed class WaitForApproach() : PippiCard(3, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Retain];
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.FromPower<VulnerablePower>(), HoverTipFactory.FromPower<WeakPower>()];
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DamageVar(16, ValueProp.Move), new DynamicVar("Turns", 3)];

    private int _heldEnds;
    private const int DamagePerTurn = 10;

    public override Task AfterAutoPostPlayPhaseEntered(PlayerChoiceContext choiceContext, Player player)
    {
        if (player == Owner && Pile?.Type == PileType.Hand)
        {
            _heldEnds++;
            DynamicVars.Damage.BaseValue += DamagePerTurn;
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
        DynamicVars.Damage.BaseValue -= _heldEnds * DamagePerTurn;
        _heldEnds = 0;
    }

    protected override void AfterDowngraded()
    {
        base.AfterDowngraded();
        DynamicVars.Damage.BaseValue += _heldEnds * DamagePerTurn;
    }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        bool ready = _heldEnds >= DynamicVars["Turns"].IntValue;
        await AttackTarget(choiceContext, cardPlay);
        if (ready && cardPlay.Target is { IsAlive: true } target)
        {
            await PowerCmd.Apply<VulnerablePower>(choiceContext, target, 1, Owner.Creature, this);
            await PowerCmd.Apply<WeakPower>(choiceContext, target, 1, Owner.Creature, this);
        }
    }

    protected override void OnUpgrade() => DynamicVars["Turns"].UpgradeValueBy(-1);
}
