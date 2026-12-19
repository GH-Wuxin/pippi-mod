using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Nodes.Cards;

namespace Pippi.PippiCode.Ancients;

// NCard is the native presentation used by hands, deck browsers and the
// removal picker. A pooled node must clear its marker when rebound to another card.
[HarmonyPatch(typeof(NCard), nameof(NCard.UpdateVisuals))]
internal static class ChordCardMarker
{
    private const string MarkerName = "PippiChordPair";

    private static void Postfix(NCard __instance)
    {
        var card = __instance.Model;
        // Retain a fallback badge only for old pairs blocked from migration by a
        // pre-existing enchantment (or a now-ineligible card). New pairs are native.
        var deckCard = card is { IsMutable: true } ? card.DeckVersion ?? card : null;
        int slot = deckCard is not null && deckCard.Enchantment is not ChordLink
            ? TwinDeckMarks.PairSlot[deckCard] : 0;
        if (slot > 0 && (!LightHandLimit.Enabled(card!.Owner) || card.Owner.GetRelic<Chord>() is not { IsMelted: false }))
            slot = 0;
        var badge = __instance.GetNodeOrNull<Panel>(MarkerName);
        if (slot is not (1 or 2))
        {
            if (badge != null) badge.Hide();
            return;
        }
        if (badge == null)
        {
            badge = new Panel { Name = MarkerName, MouseFilter = Control.MouseFilterEnum.Ignore, ZIndex = 1 };
            __instance.AddChild(badge);
            badge.SetAnchorsPreset(Control.LayoutPreset.TopRight);
            badge.OffsetLeft = -48;
            badge.OffsetRight = -20;
            badge.OffsetTop = 42;
            badge.OffsetBottom = 70;
            var label = new Label { Name = "Mark", HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center, MouseFilter = Control.MouseFilterEnum.Ignore };
            label.AddThemeFontSizeOverride("font_size", 17);
            label.AddThemeColorOverride("font_color", new Color("#fff4f8"));
            badge.AddChild(label);
            label.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        }
        var tip = badge.GetNode<Label>("Mark");
        if (tip.Text != slot.ToString())
        {
            tip.Text = slot.ToString();
            var round = new StyleBoxFlat { BgColor = new Color("#3f2448f2"),
                BorderColor = slot == 1 ? new Color("#f694c3") : new Color("#cba3f0"), CornerDetail = 12 };
            round.SetBorderWidthAll(2);
            round.SetCornerRadiusAll(14);
            badge.AddThemeStyleboxOverride("panel", round);
        }
        badge.Show();
    }
}
