using System.Runtime.CompilerServices;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Events;

namespace Pippi.PippiCode.Progression.Events;

// The default event column has a fixed top offset. A fourth button, a
// translated line break or the party label can push the last choice offscreen.
[HarmonyPatch(typeof(NEventLayout), nameof(NEventLayout.AddOptions))]
internal static class EventColumnFit
{
    private static readonly ConditionalWeakTable<NEventLayout, Column> Columns = new();

    private static void Prefix(NEventLayout __instance, EventModel ____event)
    {
        if (Columns.TryGetValue(__instance, out var current))
        {
            current.Schedule();
            return;
        }
        if (____event is not (RoomEvent or Act4.Act4Settings) &&
            !____event.CurrentOptions.Any(o => o.TextKey.StartsWith("PIPPI_", StringComparison.Ordinal)))
            return;
        if (__instance.GetNodeOrNull<VBoxContainer>("%OptionsContainer") is not { } buttons ||
            buttons.GetParent() is not VBoxContainer column || column.GetParent() != __instance)
            return;
        Columns.Add(__instance, new Column(__instance, column, buttons));
    }

    // Native combat events keep the event scene above the live hand. The game
    // hides OptionsContainer, but cannot know about its extra scroll parent.
    [HarmonyPatch(typeof(NCombatEventLayout), nameof(NCombatEventLayout.HideEventVisuals))]
    private static class CombatStarted
    {
        private static void Postfix(NCombatEventLayout __instance)
        {
            if (Columns.TryGetValue(__instance, out var column))
                column.HideChoices();
        }
    }

    private sealed class Column
    {
        private readonly NEventLayout _layout;
        private readonly VBoxContainer _column;
        private readonly VBoxContainer _buttons;
        private readonly float _originalTop;
        private readonly ScrollContainer _scroll;
        private bool _queued;

        internal Column(NEventLayout layout, VBoxContainer column, VBoxContainer buttons)
        {
            _layout = layout;
            _column = column;
            _buttons = buttons;
            _originalTop = column.OffsetTop;
            // Wrap the empty list before the game connects input, vote and
            // animation signals. Moving live buttons would fire their exit hooks.
            int slot = buttons.GetIndex();
            _scroll = new ScrollContainer
            {
                Name = "PippiEventChoices",
                HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled,
                VerticalScrollMode = ScrollContainer.ScrollMode.Auto,
                FollowFocus = true,
                MouseFilter = Control.MouseFilterEnum.Pass
            };
            column.AddChild(_scroll);
            column.MoveChild(_scroll, slot);
            buttons.Reparent(_scroll, false);
            buttons.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            layout.Resized += Schedule;
            layout.ItemRectChanged += Schedule;
            column.MinimumSizeChanged += Schedule;
            buttons.MinimumSizeChanged += Schedule;
            Schedule();
        }

        internal void HideChoices()
        {
            _scroll.MouseFilter = Control.MouseFilterEnum.Ignore;
            _scroll.Hide();
        }

        internal void Schedule()
        {
            if (_queued) return;
            _queued = true;
            Callable.From(Fit).CallDeferred();
        }

        private void Fit()
        {
            _queued = false;
            if (!GodotObject.IsInstanceValid(_column) || !_column.IsInsideTree()) return;
            if (_layout is NCombatEventLayout { HasCombatStarted: true }) return;
            // Measure in the layout's coordinates, including its vertical offset.
            var inverse = _layout.GetGlobalTransformWithCanvas().AffineInverse();
            var view = _layout.GetViewportRect();
            float top = (inverse * (view.Position + new Vector2(0, 117))).Y;
            float bottom = (inverse * (view.End - new Vector2(0, 68))).Y;
            float available = bottom - top;
            if (available <= 0) return;

            // Keep the native font size by moving the entire column up first.
            // Exceptionally long lists (e.g. a dense map in Preview) scroll with
            // focus, so the controller, vote icons and original option IDs survive.
            const float readable = .84f;
            float listHeight = _buttons.GetCombinedMinimumSize().Y;
            float header = _column.GetCombinedMinimumSize().Y - _scroll.GetCombinedMinimumSize().Y;
            float limit = Math.Max(180, available / readable - header);
            _scroll.ClipContents = listHeight > limit;
            // When everything fits, the native buttons are the only hit targets.
            _scroll.MouseFilter = _scroll.ClipContents
                ? Control.MouseFilterEnum.Pass : Control.MouseFilterEnum.Ignore;
            listHeight = Math.Min(listHeight, limit);
            _scroll.CustomMinimumSize = new Vector2(0, listHeight);
            float height = Math.Max(1, header + listHeight);
            float scale = Math.Min(1, available / height);
            float desired = _layout.Size.Y * _column.AnchorTop + _originalTop;
            _column.PivotOffset = new Vector2(_column.Size.X / 2, 0);
            _column.Scale = Vector2.One * scale;
            _column.Position = new Vector2(_column.Position.X, Math.Clamp(desired, top, Math.Max(top, bottom - height * scale)));
        }
    }
}
