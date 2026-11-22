using System.Reflection;
using BaseLib.Utils;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.addons.mega_text;
using MegaCrit.Sts2.Core.Entities.Merchant;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using MegaCrit.Sts2.Core.Nodes.Screens.Shops;
using PippiCharacter = Pippi.PippiCode.Character.Pippi;

namespace Pippi.PippiCode.Progression;

internal static class PpShopUi
{
    private const string ButtonScene = "res://scenes/ui/abandon_run_no_button.tscn";
    private sealed record PaymentButtons(NPopupYesNoButton Substitute, NPopupYesNoButton Priority);

    private static readonly SpireField<NMerchantInventory, PaymentButtons?> Controls = new(() => null);
    private static readonly SpireField<MegaLabel, (int Minimum, int Maximum)?> PriceFontSizes = new(() => null);

    [HarmonyPatch(typeof(NMerchantInventory), nameof(NMerchantInventory.Initialize))]
    private static class AddPaymentControls
    {
        private static void Postfix(NMerchantInventory __instance, MerchantInventory inventory,
            Control ____slotsContainer, bool ____isInputBlocked)
        {
            var player = inventory.Player;
            if (player.Character is not PippiCharacter || inventory.IsBlitzShop)
                return;

            var panel = new Control
            {
                Name = "PippiPayment",
                MouseFilter = Control.MouseFilterEnum.Ignore,
            };
            ____slotsContainer.AddChild(panel);
            panel.AnchorLeft = panel.AnchorRight = 0.5f;
            panel.OffsetLeft = -204;
            panel.OffsetRight = 204;
            panel.OffsetTop = 18;
            panel.OffsetBottom = 129;

            var substitute = MakeButton(panel, "PippiUsePp", 0, "substitute_tip");
            var priority = MakeButton(panel, "PippiPaymentOrder", 210, "priority_tip");
            var buttons = new PaymentButtons(substitute, priority);
            Controls[__instance] = buttons;
            SetInput(buttons, ____isInputBlocked);
            substitute.Released += _ => PpMerchant.TogglePp(player);
            priority.Released += _ => PpMerchant.TogglePriority(player);

            var summary = new MegaLabel
            {
                Name = "PippiPaymentSummary",
                Position = new Vector2(0, 78),
                Size = new Vector2(408, 28),
                HorizontalAlignment = HorizontalAlignment.Center,
                MouseFilter = Control.MouseFilterEnum.Ignore,
            };
            summary.AddThemeFontOverride("font", substitute.GetNode<MegaLabel>("%Label").GetThemeFont("font"));
            summary.AddThemeFontSizeOverride("font_size", 22);
            summary.AddThemeColorOverride("font_color", StsColors.cream);
            summary.AddThemeColorOverride("font_outline_color", new Color("30221a"));
            summary.AddThemeConstantOverride("outline_size", 5);
            panel.AddChild(summary);

            bool hasReceipt = false;
            void RefreshPrices(Player changed)
            {
                if (changed != player)
                    return;

                foreach (var slot in __instance.GetAllSlots())
                    UpdatePrice(slot);
                PippiModCompatibility.RefreshMintyPreview(player);
            }

            void RefreshPreferences(Player changed)
            {
                if (changed != player)
                    return;

                bool enabled = PpMerchant.UsesPp(player);
                substitute.SetText(Text(enabled ? "substitute_on" : "substitute_off").GetFormattedText());
                priority.SetText(Text(PpMerchant.PrefersGold(player) ? "gold_first" : "pp_first").GetFormattedText());
                if (!hasReceipt)
                {
                    var details = Text(enabled && PpWallet.ShopRefund(player) > 0 ? "supporter_rate" : enabled ? "rate" : "gold_only");
                    details.Add("Cap", PpWallet.ShopRefund(player));
                    summary.SetTextAutoSize(details.GetFormattedText());
                }
                RefreshPrices(player);
            }

            void ShowReceipt(Player changed, PpMerchant.Checkout payment)
            {
                if (changed != player)
                    return;

                hasReceipt = true;
                var receipt = Text(payment.RefundPp > 0 ? "paid_refund" : "paid");
                receipt.Add("Payment", FormatPayment(payment));
                receipt.Add("Refund", payment.RefundPp);
                summary.SetTextAutoSize(receipt.GetFormattedText());
            }

            PpMerchant.PreferencesChanged += RefreshPreferences;
            PpMerchant.Paid += ShowReceipt;
            PpWallet.Changed += RefreshPrices;
            panel.TreeExiting += () =>
            {
                PpMerchant.PreferencesChanged -= RefreshPreferences;
                PpMerchant.Paid -= ShowReceipt;
                PpWallet.Changed -= RefreshPrices;
                Controls[__instance] = null;
            };
            RefreshPreferences(player);
            LinkNavigation(__instance, buttons);
        }
    }

    [HarmonyPatch]
    private static class PriceLabels
    {
        private static IEnumerable<MethodBase> TargetMethods()
        {
            Type[] slots = [typeof(NMerchantCard), typeof(NMerchantPotion), typeof(NMerchantRelic), typeof(NMerchantCardRemoval)];
            foreach (var slot in slots)
                yield return AccessTools.DeclaredMethod(slot, "UpdateVisual");
        }

        private static void Postfix(NMerchantSlot __instance) => UpdatePrice(__instance);
    }

    [HarmonyPatch]
    private static class PaymentInput
    {
        private static IEnumerable<MethodBase> TargetMethods()
        {
            yield return AccessTools.Method(typeof(NMerchantInventory), nameof(NMerchantInventory.BlockInput));
            yield return AccessTools.Method(typeof(NMerchantInventory), nameof(NMerchantInventory.UnblockInput));
        }

        private static void Postfix(NMerchantInventory __instance, bool ____isInputBlocked)
        {
            if (Controls[__instance] is { } buttons)
                SetInput(buttons, ____isInputBlocked);
        }
    }

    [HarmonyPatch]
    private static class PaymentNavigation
    {
        private static IEnumerable<MethodBase> TargetMethods() =>
        [
            AccessTools.DeclaredMethod(typeof(NMerchantInventory), "UpdateNavigation"),
            AccessTools.DeclaredMethod(typeof(NFakeMerchantInventory), "UpdateNavigation")
        ];

        private static void Postfix(NMerchantInventory __instance)
        {
            if (Controls[__instance] is { } buttons)
                LinkNavigation(__instance, buttons);
        }
    }

    private static void UpdatePrice(NMerchantSlot slot)
    {
        if (slot.Entry is not { IsStocked: true } entry || !PpMerchant.Supports(entry) ||
            slot.GetNodeOrNull<MegaLabel>("%CostLabel") is not { } label)
            return;

        var payment = PpMerchant.Quote(entry.Player, entry.Cost);
        if (slot is NMerchantPotion or NMerchantRelic)
        {
            var original = PriceFontSizes[label] ?? (label.MinFontSize, label.MaxFontSize);
            PriceFontSizes[label] = original;
            bool mixed = payment.Gold > 0 && payment.Pp > 0;
            int maximum = mixed ? Math.Min(original.Maximum, 26) : original.Maximum;
            label.MinFontSize = Math.Min(original.Minimum, maximum);
            label.MaxFontSize = maximum;
        }

        var price = Text(payment.Pp == 0 ? "slot_gold" : payment.Gold == 0 ? "pp_amount" : "slot_mixed");
        price.Add("Gold", payment.Gold);
        price.Add("Pp", payment.Pp);
        label.SetTextAutoSize(price.GetFormattedText());
        label.Modulate = !payment.Affordable ? StsColors.red
            : entry is MerchantCardEntry { IsOnSale: true } ? StsColors.green : StsColors.cream;

        if (label.GetParent().GetChildren().OfType<TextureRect>().FirstOrDefault() is { } coin)
            coin.Visible = payment.Gold > 0 || payment.Pp == 0;
    }

    private static NPopupYesNoButton MakeButton(Control panel, string name, float x, string tooltip)
    {
        var button = GD.Load<PackedScene>(ButtonScene).Instantiate<NPopupYesNoButton>();
        button.Name = name;
        button.TooltipText = Text(tooltip).GetFormattedText();
        button.FocusMode = Control.FocusModeEnum.All;
        panel.AddChild(button);
        button.Position = new Vector2(x, 0);
        var hotkeyIcon = button.GetNode<Control>("HotkeyIcon");
        hotkeyIcon.Modulate = Colors.Transparent;
        hotkeyIcon.MouseFilter = Control.MouseFilterEnum.Ignore;
        button.DisconnectHotkeys();
        return button;
    }

    private static void SetInput(PaymentButtons buttons, bool blocked)
    {
        buttons.Substitute.SetEnabled(!blocked);
        buttons.Priority.SetEnabled(!blocked);
        if (blocked)
            return;

        // The prefab is also used in confirmation dialogs. Keep the shop's own Back hotkeys.
        buttons.Substitute.DisconnectHotkeys();
        buttons.Priority.DisconnectHotkeys();
    }

    private static void LinkNavigation(NMerchantInventory inventory, PaymentButtons buttons)
    {
        var stock = inventory.GetNodeOrNull<Control>("%CharacterCards")?.GetChildren().OfType<NMerchantCard>()
            .Where(slot => slot.Entry is { IsStocked: true }).ToArray();
        var closest = stock is { Length: > 0 } ? stock[stock.Length / 2]
            : inventory.GetAllSlots().FirstOrDefault(slot => slot.Entry is { IsStocked: true });
        if (closest is null)
            return;

        closest.FocusNeighborTop = closest.GetPathTo(buttons.Substitute);
        buttons.Substitute.FocusNeighborBottom = buttons.Substitute.GetPathTo(closest);
        buttons.Priority.FocusNeighborBottom = buttons.Priority.GetPathTo(closest);
        buttons.Substitute.FocusNeighborRight = buttons.Substitute.GetPathTo(buttons.Priority);
        buttons.Priority.FocusNeighborLeft = buttons.Priority.GetPathTo(buttons.Substitute);
    }

    private static LocString Text(string key) => new("gameplay_ui", $"PIPPI_PP_SHOP.{key}");

    private static string FormatPayment(PpMerchant.Checkout payment)
    {
        var text = Text(payment.Pp == 0 ? "gold_amount" : payment.Gold == 0 ? "pp_amount" : "mixed_amount");
        text.Add("Gold", payment.Gold);
        text.Add("Pp", payment.Pp);
        return text.GetFormattedText();
    }
}
