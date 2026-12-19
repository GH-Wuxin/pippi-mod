using System.Runtime.CompilerServices;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Commands.Builders;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.Factories;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;
using Pippi.PippiCode.Cards;
using Pippi.PippiCode.Character;
using Pippi.PippiCode.Powers;

namespace Pippi.PippiCode.Powers;

// ComboPower already spans one combat on each Pippi. Keep state per seat and
// receive native command callbacks even for other characters' generated cards.
public sealed partial class ComboPower
{
    private ChartRules Chart => ChartRules.For(Owner.Player!);
    public override Task BeforeSideTurnStart(PlayerChoiceContext ctx, CombatSide side, IReadOnlyList<Creature> participants, ICombatState combat)
    {
        if (side!=CombatSide.Player || !participants.Contains(Owner)) return Task.CompletedTask;
        Chart.StartTurn();
        return Owner.GetPower<ParryInkPower>() is { } guard ? PowerCmd.Remove(guard) : Task.CompletedTask;
    }

    public override Task BeforeSideTurnEnd(PlayerChoiceContext ctx, CombatSide side, IEnumerable<Creature> participants) =>
        side==CombatSide.Player && participants.Contains(Owner) ? Chart.Finish(ctx) : Task.CompletedTask;


    public override Task AfterCardChangedPiles(CardModel card,PileType oldPileType,AbstractModel? clonedBy)
    {
        if (card.Owner == Owner.Player && Owner.Player?.PlayerCombatState != null)
        {
            Chart.Moved(card, oldPileType);
            Chart.RefreshLightPreviews();
        }
        return Task.CompletedTask;
    }
    public override Task AfterCardExhausted(PlayerChoiceContext ctx,CardModel card,bool causedByEthereal) =>
        card.Owner==Owner.Player ? Chart.Exhausted(ctx,card) : Task.CompletedTask;
    public override async Task AfterCardPlayedLate(PlayerChoiceContext ctx, CardPlay play)
    {
        if (play.Player != Owner.Player) return;
        await Chart.EndPlay(ctx, play);
        Chart.RefreshLightPreviews();
    }

    private void RefreshBlockCards()
    {
        if (LightMode.For(Owner.Player)) Chart.RefreshLightPreviews();
        else Chart.RefreshNormalPreviews();
    }

    public override Task AfterBlockGained(Creature creature, decimal amount, ValueProp props, CardModel? cardSource)
    {
        if (creature == Owner && Owner.Player?.PlayerCombatState != null) RefreshBlockCards();
        return Task.CompletedTask;
    }

    public override Task AfterBlockCleared(Creature creature)
    {
        if (creature == Owner && Owner.Player?.PlayerCombatState != null) RefreshBlockCards();
        return Task.CompletedTask;
    }
    public override CardLocation ModifyCardPlayResultLocation(CardModel card,bool autoPlay,ResourceInfo resources,CardLocation location) =>
        card.Owner==Owner.Player && LightMode.For(Owner.Player) ? Chart.Redirect(card,autoPlay,location) : location;
    public override int ModifyCardPlayCount(CardModel card,Creature? target,int count) =>
        card.Owner==Owner.Player && LightMode.For(Owner.Player) ? count+Chart.Replays(card) : count;
    public override Task BeforeAttack(AttackCommand command)
    {
        if (command.Attacker==Owner) Chart.Attacking(command);
        return Task.CompletedTask;
    }
    public override int ModifyAttackHitCount(AttackCommand attack,int count) =>
        attack.Attacker==Owner ? count + Chart.AdditionalHits(attack) : count;
    public override Task AfterAttack(PlayerChoiceContext ctx,AttackCommand command) => Chart.Attacked(ctx,command);
    public override decimal ModifyDamageAdditive(Creature? target,decimal amount,ValueProp props,Creature? dealer,
        CardModel? cardSource,CardPlay? cardPlay) =>
        IsMutable && Owner.Player?.PlayerCombatState!=null && LightMode.For(Owner.Player)
            ? Chart.HitDelta(dealer,target,cardPlay,props) : 0;
    public override bool TryModifyEnergyCostInCombat(CardModel card,decimal originalCost,out decimal modifiedCost)
    {
        modifiedCost=originalCost;
        if (card.Owner!=Owner.Player || Owner.Player?.PlayerCombatState==null || originalCost<=0) return false;
        if (Chart.FreeFromQuaver(card))
        {
            modifiedCost = 0;
            return true;
        }
        if (card is not (ImageMaterial or AngeDuBlancPur)) return false;
        modifiedCost=Math.Max(0,originalCost-Chart.HeldDiscount(card));
        return modifiedCost!=originalCost;
    }
}
