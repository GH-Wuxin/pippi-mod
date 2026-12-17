using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using MegaCrit.Sts2.Core.Random;
using Pippi.PippiCode.Character;
using Pippi.PippiCode.Relics;

namespace Pippi.PippiCode.Ancients;

public abstract class MochaRelic : PippiRelic
{
    public override RelicRarity Rarity => RelicRarity.Ancient;
    protected bool Light => LightMode.For(Owner);
    protected bool Revised => IsMutable && LightHandLimit.Enabled(Owner);
    protected int Turn => Owner.PlayerCombatState?.TurnNumber ?? 0;
    protected static bool IsBeat(CardType type) => type is CardType.Attack or CardType.Skill;
    internal virtual bool CanOffer(Player player) => true;

    protected CardSelectorPrefs Choose(int min, int max) =>
        new(SelectionScreenPrompt, min, max) { Cancelable = min == 0, RequireManualConfirmation = true };
}

public sealed class ScoreSwap : MochaRelic
{
    public override bool HasUponPickupEffect => true;

    internal override bool CanOffer(Player player)
    {
        if (LightHandLimit.Enabled(player))
        {
            var charts = Charts(player);
            return player.Deck.Cards.Any(c => c.IsTransformable && charts.Any(other => Match(c,other)));
        }
        var pool = AvailableCards(player);
        return player.Deck.Cards.Any(card => CanSwap(card, pool, LightMode.For(player)));
    }

    public override async Task AfterObtained()
    {
        if (Revised)
        {
            var charts = Charts(Owner);
            var selected = (await CardSelectCmd.FromDeckGeneric(Owner,
                new(new LocString("relics",Id.Entry + ".chartPrompt"),0,3)
                    { Cancelable = true, RequireManualConfirmation = true },
                c => c.IsTransformable && charts.Any(other => Match(c,other)))).ToArray();
            var random = new Rng(Owner, Id);
            foreach (var card in selected)
            {
                var options = charts.Where(other => Match(card,other)).ToArray();
                var chart = Owner.RunState.CreateCard(options[random.NextInt(options.Length)], Owner);
                if (card.IsUpgraded && chart.IsUpgradable) CardCmd.Upgrade(chart, CardPreviewStyle.None);
                await CardCmd.Transform(card, chart, CardPreviewStyle.EventLayout);
            }
            return;
        }
        var pool = AvailableCards(Owner);
        var originals = (await CardSelectCmd.FromDeckForRemoval(Owner, Choose(0, Light ? 2 : 3),
            card => CanSwap(card, pool, Light))).ToArray();
        var rng = new Rng(Owner, Id);
        var context = new BlockingPlayerChoiceContext();
        foreach (var original in originals)
        {
            List<CardModel> choices = [];
            if (Light)
            {
                AddChoices(choices, pool, rng, CardRarity.Uncommon, 2, original);
                AddChoices(choices, pool, rng, CardRarity.Rare, 1, original);
            }
            else
            {
                AddChoices(choices, pool, rng, CardRarity.Rare, 3, original);
            }

            try
            {
                if (choices.Count == 0)
                    continue;
                if (!Light)
                    foreach (var choice in choices.Where(card => card.IsUpgradable))
                        CardCmd.Upgrade(choice, CardPreviewStyle.None);
                var selected = (await CardSelectCmd.FromSimpleGrid(context, choices, Owner, Choose(1, 1))).SingleOrDefault();
                if (selected is not null)
                    await CardCmd.Transform(original, selected, CardPreviewStyle.EventLayout);
            }
            finally
            {
                foreach (var choice in choices.Where(card => !Owner.Deck.Cards.Contains(card)))
                    Owner.RunState.RemoveCard(choice);
            }
        }
    }

    // Basic deck cards use the common reward tier, not the two starter tracks.
    private static bool Match(CardModel card, CardModel other) =>
        card.Type is not (CardType.Status or CardType.Curse) &&
        other.Rarity == (card.Rarity == CardRarity.Basic ? CardRarity.Common : card.Rarity) &&
        other.Id != card.Id;

    private static CardModel[] Charts(Player player) =>
        player.Character.CardPool.GetUnlockedCards(player.UnlockState, player.RunState.CardMultiplayerConstraint)
            .OfType<Cards.BeatmapCard>()
            .Where(card => card.Rarity is CardRarity.Common or CardRarity.Uncommon or CardRarity.Rare)
            .DistinctBy(card => card.Id).OrderBy(card => card.Id.Entry, StringComparer.Ordinal).Cast<CardModel>().ToArray();

    private static CardModel[] AvailableCards(Player player) =>
        player.Character.CardPool.GetUnlockedCards(player.UnlockState, player.RunState.CardMultiplayerConstraint)
            .Where(card => card.Rarity is CardRarity.Uncommon or CardRarity.Rare)
            .OrderBy(card => card.Id.Entry, StringComparer.Ordinal).ToArray();

    private static bool CanSwap(CardModel card, IEnumerable<CardModel> pool, bool light) =>
        card.IsRemovable && (light
            ? IsBeat(card.Type) && pool.Any(candidate => candidate.Type == card.Type && candidate.Id != card.Id)
            : pool.Any(candidate => candidate.Rarity == CardRarity.Rare && candidate.Id != card.Id));

    private void AddChoices(List<CardModel> choices, IEnumerable<CardModel> pool, Rng rng, CardRarity rarity,
        int count, CardModel original)
    {
        var candidates = pool.Where(card => card.Rarity == rarity && (!Light || card.Type == original.Type) &&
            card.Id != original.Id).ToList();
        for (int i = 0; i < count && candidates.Count > 0; i++)
        {
            int index = rng.NextInt(candidates.Count);
            choices.Add(Owner.RunState.CreateCard(candidates[index], Owner));
            candidates.RemoveAt(index);
        }
    }
}

public sealed class Tuning : MochaRelic
{
    public override bool HasUponPickupEffect => !Revised;

    internal override bool CanOffer(Player player) => LightHandLimit.Enabled(player) || player.Deck.Cards.Any(card => Eligible(card, LightMode.For(player)));

    public override async Task AfterObtained()
    {
        if (Revised) return;
        var selected = await CardSelectCmd.FromDeckGeneric(Owner, Light ? Choose(1, 1) : Choose(0, 3),
            card => Eligible(card, Light));
        foreach (var card in selected)
            TwinDeckMarks.ReduceEnergyCost(card, Light ? 1 : 2);
        CardCmd.Preview(selected.ToArray());
    }

    private static bool Eligible(CardModel card, bool light) =>
        (light ? card.Type == CardType.Power : IsBeat(card.Type)) &&
        !card.EnergyCost.CostsX && card.EnergyCost.GetWithModifiers(CostModifiers.None) >= 1;
}

public sealed class FirstPick : MochaRelic
{
    public override bool HasUponPickupEffect => true;

    public override async Task AfterObtained()
    {
        if (Revised)
        {
            var opening = (await CardSelectCmd.FromDeckGeneric(Owner,
                new(new LocString("relics", Id.Entry + ".innatePrompt"),0,2)
                    { Cancelable = true, RequireManualConfirmation = true },
                c => c.IsUpgradable || !c.Keywords.Contains(CardKeyword.Innate))).ToArray();
            if (opening.Length == 0) return;
            foreach (var card in opening) TwinDeckMarks.MakeInnate(card);
            if (opening.Any(c => c.IsUpgradable))
            {
                var upgrade = await CardSelectCmd.FromDeckGeneric(Owner,
                    new(new LocString("relics",Id.Entry + ".upgradePrompt"),1),
                    c => c.IsUpgradable && opening.Contains(c));
                foreach (var card in upgrade) CardCmd.Upgrade(card,CardPreviewStyle.None);
            }
            CardCmd.Preview(opening);
            return;
        }
        var selected = await CardSelectCmd.FromDeckGeneric(Owner, Choose(0, Light ? 2 : 3),
            card => card.IsUpgradable || !card.Keywords.Contains(CardKeyword.Innate));
        foreach (var card in selected)
        {
            if (card.IsUpgradable)
                CardCmd.Upgrade(card, CardPreviewStyle.None);
            TwinDeckMarks.MakeInnate(card);
            CardCmd.Preview(card);
        }
    }

    public override decimal ModifyHandDraw(Player player, decimal count) =>
        player == Owner && Turn == 1 && !Light ? count + 3 : count;
}
