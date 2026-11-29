using BaseLib.Abstracts;
using BaseLib.Utils;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.RestSite;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using Godot;
using Pippi.PippiCode.Character;

namespace Pippi.PippiCode.Progression;

internal sealed class PpRestOption(Player owner, RestSiteOption action)
    : CustomRestSiteOption(owner)
{
    public const int RestPrice = 60;
    private const int SmithPrice = 100;
    private const int RepeatSurcharge = 40;
    private static readonly SavedSpireField<Player, int> PaidHeals = new(() => 0, "PippiPaidCampHeals");
    private static readonly SavedSpireField<Player, int> PaidSmiths = new(() => 0, "PippiPaidCampSmiths");
    private readonly (int BasePrice, SavedSpireField<Player, int> Count) _rate =
        action is HealRestSiteOption ? (RestPrice, PaidHeals) : (SmithPrice, PaidSmiths);
    private bool _couponUsed;

    public int Price => Math.Max(0, _rate.BasePrice + RepeatSurcharge * _rate.Count[Owner] - PpWallet.RestDiscount(Owner));
    public override string OptionId => action.OptionId;
    public override string CustomIconPath => PpWallet.IconPath;
    public override bool IsEnabled => action.IsEnabled && PpWallet.Balance(Owner) >= Price;
    public override LocString Description => WithPrice("description", action.Description);

    public LocString PricedTitle => WithPrice("name", action.Title);

    internal static void Initialize()
    {
        _ = PaidHeals.Name;
        _ = PaidSmiths.Name;
    }

    public override async Task<bool> OnSelect()
    {
        int price = Price;
        if (!action.IsEnabled || !PpWallet.TrySpend(Owner, price))
            return false;

        int coupon = PpWallet.TakeRestDiscount(Owner);
        bool completed = false;
        try
        {
            completed = await action.OnSelect();
            if (completed)
            {
                _rate.Count[Owner]++;
                _couponUsed = coupon > 0;
            }
            return completed;
        }
        finally
        {
            if (!completed)
            {
                PpWallet.BankCoupons(Owner, 0, coupon);
                PpWallet.Refund(Owner, price);
            }
        }
    }

    public override Task DoLocalPostSelectVfx(CancellationToken ct)
    {
        if (_couponUsed && NRestSiteRoom.Instance is { } room)
        {
            _couponUsed = false;
            PippiSkillDisplay.UiAccent(room, room.GetGlobalRect().GetCenter() + new Vector2(0, 120), SkillStyle.CampOvertime);
        }
        return action.DoLocalPostSelectVfx(ct);
    }
    public override Task DoRemotePostSelectVfx() => action.DoRemotePostSelectVfx();

    private LocString WithPrice(string field, LocString actionText)
    {
        var text = new LocString("rest_site_ui", $"PIPPI_PP_ACTION.{field}");
        text.Add("Action", actionText);
        text.Add("Price", Price);
        text.Add("Increase", RepeatSurcharge);
        return text;
    }
}
