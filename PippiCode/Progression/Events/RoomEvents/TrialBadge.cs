using System.Runtime.CompilerServices;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Relics;

namespace Pippi.PippiCode.Progression.Events;

// Do not overwrite the native counter. Some borrowable relics use it themselves.
[HarmonyPatch(typeof(NRelicInventoryHolder), "RefreshAmount")]
internal static class TrialBadge
{
    private static readonly ConditionalWeakTable<RelicModel, WeakReference<Label>> Labels = new();

    private static void Postfix(NRelicInventoryHolder __instance)
    {
        if (__instance.Relic?.Model is not { IsMutable: true, Owner: { } owner } item ||
            RoomEventProgress.Get(owner).Loan is not { Trial: true } loan || !loan.Borrowed.Contains(item.Id)) return;
        if (LabelFor(item) == null)
        {
            var badge = new Label
            {
                Name = "PippiTrialBadge", Position = new Vector2(-4, -8),
                MouseFilter = Control.MouseFilterEnum.Ignore, ZIndex = 3
            };
            badge.AddThemeFontSizeOverride("font_size", 17);
            badge.AddThemeConstantOverride("outline_size", 6);
            badge.AddThemeColorOverride("font_outline_color", new Color("301536"));
            __instance.Relic.AddChild(badge);
            Labels.AddOrUpdate(item, new(badge));
        }
        Refresh(item);
    }

    private static Label? LabelFor(RelicModel item) =>
        Labels.TryGetValue(item, out var weak) && weak.TryGetTarget(out var text) &&
        GodotObject.IsInstanceValid(text) ? text : null;

    internal static void Refresh(RelicModel item)
    {
        if (LabelFor(item) is { } badge)
            badge.Text = "Q " + RoomEventProgress.Get(item.Owner).Loan?.Remaining;
    }

    internal static void Promote(RelicModel item)
    {
        if (LabelFor(item) is not { } badge || !badge.IsInsideTree()) return;
        Labels.Remove(item);
        badge.Text = "Ranked";
        badge.Modulate = new Color("80f6ad");
        var tween = badge.CreateTween();
        tween.TweenProperty(badge, "position:y", -32f, .32);
        tween.TweenInterval(.75);
        tween.TweenProperty(badge, "modulate:a", 0f, .32);
        tween.TweenCallback(Callable.From(badge.QueueFree));
    }
}
