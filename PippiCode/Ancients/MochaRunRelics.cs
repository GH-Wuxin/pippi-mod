using BaseLib.Abstracts;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Models;
using Pippi.PippiCode.Progression;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.RestSite;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using MegaCrit.Sts2.Core.Rewards;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.ValueProps;
using Pippi.PippiCode.Character;

namespace Pippi.PippiCode.Ancients;

public sealed class Rehearsal : MochaRelic
{
    public override bool HasUponPickupEffect => !Revised;
    private bool _rehearsed;
    internal override bool CanOffer(Player player) => !LightHandLimit.Enabled(player) ||
        player.Deck.Cards.Any(c => RankedGifts.Chart(c) && c.IsUpgradable);
    public override Task BeforeCombatStart()
    {
        _rehearsed = false;
        return Task.CompletedTask;
    }

    public override Task AfterShuffle(PlayerChoiceContext context, Player shuffler)
    {
        if (!Revised || _rehearsed || shuffler != Owner || Owner.PlayerCombatState == null) return Task.CompletedTask;
        _rehearsed = true;
        var charts = new[] { PileType.Hand, PileType.Draw, PileType.Discard, PileType.Exhaust, PileType.Play }
            .SelectMany(type => type.GetPile(Owner).Cards).Where(c => RankedGifts.Chart(c) && c.IsUpgradable).ToArray();
        CardCmd.Upgrade(charts, CardPreviewStyle.None);
        Flash();
        return Task.CompletedTask;
    }

    public override async Task AfterObtained()
    {
        if (Revised) return;
        var selected = await CardSelectCmd.FromDeckForUpgrade(Owner, Choose(0, Light ? 3 : 4));
        foreach (var card in selected)
            CardCmd.Upgrade(card, CardPreviewStyle.EventLayout);
    }

    public override bool TryModifyRestSiteOptions(Player player, ICollection<RestSiteOption> options)
    {
        if (Revised || player != Owner || options.Any(option => option is RehearsalRestOption))
            return false;
        options.Add(new RehearsalRestOption(player, PackedIconPath));
        return true;
    }
}

internal sealed class RehearsalRestOption(Player owner, string iconPath) : CustomRestSiteOption(owner)
{
    private const int LifeCost = 5;
    private int Count => LightMode.For(Owner) ? 2 : 4;
    public override string OptionId => "PIPPI_REHEARSAL";
    public override string CustomIconPath => iconPath;
    public override bool IsEnabled => Owner.Creature.CurrentHp > LifeCost && Owner.Deck.Cards.Any(card => card.IsUpgradable);

    public override LocString Description
    {
        get
        {
            var text = base.Description;
            text.Add("Life", LifeCost);
            text.Add("Count", Count);
            return text;
        }
    }

    public override async Task<bool> OnSelect()
    {
        if (!IsEnabled)
            return false;
        var prefs = new CardSelectorPrefs(CardSelectorPrefs.UpgradeSelectionPrompt, 0, Count)
        {
            Cancelable = true,
            RequireManualConfirmation = true,
        };
        var chosen = (await CardSelectCmd.FromDeckForUpgrade(Owner, prefs)).ToArray();
        if (chosen.Length == 0)
            return false;

        await CreatureCmd.Damage(new ThrowingPlayerChoiceContext(), Owner.Creature, LifeCost, ValueProp.Unpowered, null, null);
        foreach (var card in chosen)
            CardCmd.Upgrade(card, CardPreviewStyle.MessyLayout);
        return true;
    }
}

public sealed class PerformanceFee : MochaRelic
{
    public override bool HasUponPickupEffect => !Revised;

    private bool _paid;
    public override Task BeforeCombatStart()
    {
        _paid = Revised && (Act4.PurifiedGifts.Clean(this) || PpWallet.TrySpend(Owner, 27));
        return Task.CompletedTask;
    }

    public override Task BeforeHandDraw(Player player, PlayerChoiceContext context, ICombatState combat)
    {
        if (!_paid || player != Owner) return Task.CompletedTask;
        Flash();
        return PlayerCmd.GainEnergy(1,Owner);
    }

    public override Task AfterObtained() => Revised ? Task.CompletedTask : PlayerCmd.GainGold(Light ? 350 : 500, Owner);

    public override bool TryModifyRewards(Player player, List<Reward> rewards, AbstractRoom? room)
    {
        if (Revised || player != Owner || room is not CombatRoom || Owner.RunState.CurrentActIndex != 1)
            return false;
        bool changed = false;
        for (int index = rewards.Count - 1; index >= 0; index--)
        {
            if (rewards[index] is not GoldReward gold || gold.ToSerializable().WasGoldStolenBack)
                continue;
            int amount = Light ? 0 : gold.Amount / 2;
            if (amount == 0)
                rewards.RemoveAt(index);
            else
                rewards[index] = new GoldReward(amount, player);
            changed = true;
        }
        return changed;
    }
}
