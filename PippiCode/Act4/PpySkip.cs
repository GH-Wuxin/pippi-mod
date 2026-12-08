using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Multiplayer.Game;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Runs;

namespace Pippi.PippiCode.Act4;

// Keep native page numbers, per-player votes, and the host's shared decision.
// Only this dialogue requires unanimity for its second option.
internal static class PpySkip
{
    internal static bool Unanimous(IReadOnlyList<uint?> votes) =>
        votes.Count > 0 && votes.All(v => v == PpyTransition.SkipIndex);

    [HarmonyPatch(typeof(EventSynchronizer), "ChooseSharedEventOption")]
    private static class Resolve
    {
        private static void Prefix(EventSynchronizer __instance, List<uint?> ____playerVotes)
        {
            if (__instance.Events.FirstOrDefault() is not PpyBeforeFourthAct { CanSkip: true } ||
                Unanimous(____playerVotes)) return;
            // Vanilla samples one vote. Keep that RNG step but make a split vote advance one line.
            for (int i = 0; i < ____playerVotes.Count; i++) ____playerVotes[i] = 0;
        }
    }

    // If the host votes last, the native call resolves the page before it sends
    // the individual vote. Only the shared decision should reach the next page.
    [HarmonyPatch(typeof(EventSynchronizer), nameof(EventSynchronizer.ChooseLocalOption))]
    private static class LastHostVote
    {
        private static readonly Action<EventSynchronizer,Player,uint,uint> Vote =
            AccessTools.Method(typeof(EventSynchronizer), "PlayerVotedForSharedOptionIndex")
                .CreateDelegate<Action<EventSynchronizer,Player,uint,uint>>();

        private static bool Prefix(EventSynchronizer __instance, int index, uint ____pageIndex)
        {
            if (__instance.Events.FirstOrDefault() is not PpyBeforeFourthAct ||
                RunManager.Instance.NetService.Type != NetGameType.Host ||
                __instance.GetLocalEvent().Owner is not { } local ||
                local.RunState.Players.Any(p => p != local && __instance.GetPlayerVote(p) == null))
                return true;
            Vote(__instance, local, (uint)index, ____pageIndex);
            return false;
        }
    }

    // Native split-vote animations assume the result was chosen at random and
    // point at the normal option buttons. One of those is hidden here.
    [HarmonyPatch(typeof(NEventRoom), "BeforeOptionChosen")]
    private static class DialoguePacing
    {
        private static bool Prefix(NEventRoom __instance, MegaCrit.Sts2.Core.Models.EventModel ____event, ref Task __result)
        {
            if (____event is not PpyBeforeFourthAct) return true;
            __instance.Layout?.DisableEventOptions();
            __result = Task.CompletedTask;
            return false;
        }
    }

    [HarmonyPatch(typeof(NEventRoom), "SetOptions")]
    private static class ShowButton
    {
        private static void Postfix(NEventRoom __instance, MegaCrit.Sts2.Core.Models.EventModel __0)
        {
            if (__0 is not PpyBeforeFourthAct dialogue || __instance.Layout is not { } layout) return;
            var options = layout.GetNode<Control>("%OptionsContainer");
            var skip = layout.GetNodeOrNull<TextureButton>("PippiSkip");
            if (!dialogue.CanSkip)
            {
                skip?.Hide();
                options.Hide();
                return;
            }

            var buttons = layout.OptionButtons.ToArray();
            if (buttons.Length != 2) return;
            skip ??= Create(layout, dialogue, __instance);
            if (skip == null) return; // The localized second event option remains usable.
            buttons[PpyTransition.SkipIndex].Hide();
            var next = buttons[0];
            next.FocusNeighborRight = next.FocusNeighborBottom = next.FocusNeighborTop = skip.GetPath();
            skip.FocusNeighborLeft = skip.FocusNeighborTop = skip.FocusNeighborBottom = next.GetPath();
            Refresh(skip, dialogue, RunManager.Instance.EventSynchronizer);
        }
    }

    private static TextureButton? Create(Control layout, PpyBeforeFourthAct dialogue, NEventRoom room)
    {
        var texture = GD.Load<Texture2D>(PippiFourthAct.Images + "play_skip.png");
        if (texture == null) return null;
        var mask = new Bitmap();
        mask.CreateFromImageAlpha(texture.GetImage(), .12f);
        var button = new TextureButton
        {
            Name = "PippiSkip", TextureNormal = texture, TextureClickMask = mask,
            IgnoreTextureSize = true, StretchMode = TextureButton.StretchModeEnum.Scale,
            FocusMode = Control.FocusModeEnum.All, MouseDefaultCursorShape = Control.CursorShape.PointingHand,
            TooltipText = new LocString("events", dialogue.Owner!.RunState.Players.Count > 1
                ? "PIPPI_ACT4_SKIP_PARTY" : "PIPPI_ACT4_SKIP").GetFormattedText()
        };
        layout.AddChild(button);
        button.SetAnchorsPreset(Control.LayoutPreset.BottomRight);
        button.OffsetLeft = -196;
        button.OffsetTop = -149;
        button.OffsetRight = button.OffsetBottom = 0;
        var count = new Label
        {
            Name = "Votes", HorizontalAlignment = HorizontalAlignment.Right,
            Position = new Vector2(84,24), Size = new Vector2(99,40), MouseFilter = Control.MouseFilterEnum.Ignore
        };
        count.AddThemeFontSizeOverride("font_size",24);
        count.AddThemeConstantOverride("outline_size",5);
        count.AddThemeColorOverride("font_outline_color",Colors.Black);
        button.AddChild(count);
        var sync = RunManager.Instance.EventSynchronizer;
        void Update(Player _) => Refresh(button, dialogue, sync);
        sync.PlayerVoteChanged += Update;
        button.TreeExiting += () => sync.PlayerVoteChanged -= Update;
        button.Pressed += () =>
        {
            if (dialogue.CanSkip && room == NEventRoom.Instance && dialogue.CurrentOptions.Count == 2)
                room.OptionButtonClicked(dialogue.CurrentOptions[PpyTransition.SkipIndex], PpyTransition.SkipIndex);
        };
        return button;
    }

    private static void Refresh(TextureButton button, PpyBeforeFourthAct dialogue, EventSynchronizer sync)
    {
        if (!dialogue.CanSkip || dialogue.Owner is not { } owner) return;
        var players = owner.RunState.Players;
        button.GetNode<Label>("Votes").Text = players.Count > 1
            ? $"{players.Count(p => sync.GetPlayerVote(p) == PpyTransition.SkipIndex)}/{players.Count}" : "";
        button.SelfModulate = sync.GetPlayerVote(owner) == PpyTransition.SkipIndex
            ? new Color(.75f, 1f, .76f) : Colors.White;
    }
}
