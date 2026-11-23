using BaseLib.Patches.Hooks;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;
using Pippi.PippiCode.Character;

namespace Pippi.PippiCode.Powers;

public sealed class FullComboPower : PippiPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Single;
    public override string CustomPackedIconPath => $"{MainFile.ResPath}/images/ui/full_combo.tres";
    public override string CustomBigIconPath => CustomPackedIconPath;

    public override decimal ModifyDamageMultiplicative(Creature? target, decimal amount, ValueProp props,
        Creature? dealer, CardModel? cardSource, CardPlay? cardPlay) =>
        dealer == Owner && (target is null || target.Side != Owner.Side) &&
        PippiFight.For(Owner)?.FullComboUnlocked == true ? 3m : 1m;

    internal static async Task ClaimReward(PlayerChoiceContext context, Creature owner, PippiFight fight)
    {
        if (fight.FullComboRewardClaimed || owner.Player is not { } player || player.PlayerCombatState is null)
            return;
        fight.FullComboRewardClaimed = true;
        await CreatureCmd.GainBlock(owner, 30, ValueProp.Unpowered, null, fast: true);
        foreach (bool attack in new[] { true, false })
        {
            if (CombatManager.Instance.IsOverOrEnding || owner.IsDead)
                break;
            var candidates = CardPile.GetCards(player, PileType.Draw, PileType.Discard)
                .Where(card => attack ? card.Type == CardType.Attack : card.Type == CardType.Skill && card.GainsBlock)
                .ToArray();
            if (candidates.Length == 0)
                continue;
            var prompt = new LocString("gameplay_ui", attack ? "PIPPI_FC.attack" : "PIPPI_FC.block");
            var chosen = (await CardSelectCmd.FromSimpleGrid(context, candidates, player,
                new CardSelectorPrefs(prompt, 0, 1) { Cancelable = true })).FirstOrDefault();
            if (chosen is null || chosen.Pile?.Type is not (PileType.Draw or PileType.Discard))
                continue;
            if (player.PlayerCombatState.Hand.Cards.Count >= MaxHandSizePatch.GetMaxHandSize(player, CardPile.MaxCardsInHand))
            {
                var bottom = (await CardSelectCmd.FromHand(context, player,
                    new CardSelectorPrefs(new LocString("gameplay_ui", "PIPPI_FC.make_room"), 0, 1)
                    { Cancelable = true }, null, owner.GetPower<FullComboPower>()!)).FirstOrDefault();
                if (bottom is null)
                    continue;
                await CardPileCmd.Add(bottom, PileType.Draw, CardPilePosition.Bottom);
            }
            var moved = await CardPileCmd.Add(chosen, PileType.Hand);
            if (moved.success && moved.cardAdded.Pile?.Type == PileType.Hand)
                PippiBalance.GrantNextPlayFree(moved.cardAdded);
        }
    }
}
