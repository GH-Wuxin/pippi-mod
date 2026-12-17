using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;

namespace Pippi.PippiCode.Cards;

public sealed class SliderTail() : PippiCard(1, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy)
{
    private const int Scaling = 3;
    public override bool GainsBlock => true;
    protected override IEnumerable<CardKeyword> StandardKeywords => [CardKeyword.Retain];
    protected override IEnumerable<DynamicVar> StandardVars =>
        [new PeakDamageVar(16, Scaling), new BlockVar(8, ValueProp.Move)];

    protected override Task OnPlay(PlayerChoiceContext context, CardPlay play) =>
        Light ? Character.ChartRules.For(play.Player).Play(context, play) : PlayStandard(context, play);

    private async Task PlayStandard(PlayerChoiceContext context, CardPlay play)
    {
        int retained = PileType.Hand.GetPile(Owner).Cards
            .Where(card => card != this && card.ShouldRetainThisTurn).Take(2).Count();
        await PippiCardAttacks.AttackTarget(context, this, play, Scaling);
        for (int i = 0; i < retained && Owner.Creature.IsAlive; i++)
            await CreatureCmd.GainBlock(Owner.Creature, DynamicVars.Block, play);
    }

    protected override void UpgradeStandard()
    {
        DynamicVars.Damage.UpgradeValueBy(4);
        DynamicVars.Block.UpgradeValueBy(2);
    }
}
