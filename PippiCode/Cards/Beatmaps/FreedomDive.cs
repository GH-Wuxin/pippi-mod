using Pippi.PippiCode.Character;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using Pippi.PippiCode.Powers;

namespace Pippi.PippiCode.Cards;

public sealed class FreedomDive() : BeatmapCard(30, CardType.Power, CardRarity.Rare, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("Discount", 2)];

    public override bool TryModifyEnergyCostInCombat(CardModel card, decimal originalCost, out decimal modifiedCost)
    {
        modifiedCost = originalCost;
        if (card != this || originalCost <= 2)
            return false;
        int plays = CombatManager.Instance.History.CardPlaysStarted.Count(e => e.CardPlay.Player == Owner && PippiBalance.IsManual(e.CardPlay));
        modifiedCost = Math.Max(2, originalCost - plays * DynamicVars["Discount"].IntValue);
        return modifiedCost != originalCost;
    }

    public override Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (cardPlay.Player == Owner && PippiBalance.IsManual(cardPlay) && Pile?.Type == PileType.Hand)
            InvokeEnergyCostChanged();
        return Task.CompletedTask;
    }

    protected override async Task PlayBeatmap(PlayerChoiceContext context, CardPlay play)
    {
        if (!PippiBalance.FirstResolution(play))
            return;
        await PowerCmd.Apply<FreedomDivePower>(context, Owner.Creature, 1, Owner.Creature, this);
        int current = Owner.Creature.GetPower<BpmPower>()?.Amount ?? BpmPower.StartingBpm;
        if (current < FreedomDivePower.Floor)
            await GainBpm(context, FreedomDivePower.Floor - current);
    }

    protected override void OnUpgrade() => DynamicVars["Discount"].UpgradeValueBy(1);
}
