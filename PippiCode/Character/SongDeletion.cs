using System.Runtime.CompilerServices;
using BaseLib.Cards;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Nodes.Cards;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Nodes.Vfx;
using MegaCrit.Sts2.Core.Nodes.Vfx.Cards;
using MegaCrit.Sts2.Core.Saves;
using MegaCrit.Sts2.Core.Settings;
using Pippi.PippiCode.Act4;
using Pippi.PippiCode.Cards;

namespace Pippi.PippiCode.Character;

// Replays can resolve multiple times. Consume a ticket only when this card
// actually leaves its source pile. Never schedule actions from the visual.
internal static class SongDeletion
{
    private sealed record Ticket(PileType Source, string Name, string Portrait, Vector2? Center, CardModel? Original);
    private static readonly ConditionalWeakTable<CardModel, Ticket> Pending = new();
    private static PackedScene? songScene, commandScene, purgeScene;

    internal static void Track(CardModel card, PileType source, CardModel? original = null)
    {
        // Keep the native flight for powers, including generated Mod Form cards.
        // A genuine deck purge has its own ticket and still needs its animation.
        if (original == null && card.Type == CardType.Power) return;
        if (NCombatRoom.Instance == null || !LocalContext.IsMe(card.Owner)) return;
        try
        {
            var view = NCard.FindOnTable(card, source);
            Pending.AddOrUpdate(card, new Ticket(source, card.Title, card.PortraitPath, view?.GlobalPosition, original));
        }
        catch (Exception ex) { MainFile.Logger.Warn($"Card unavailable: {ex.Message}"); }
    }

    private static CardModel? PurgeSource(CardModel card) =>
        card is PippiCard && !card.IsDupe && card.Keywords.Contains(BaseLibKeywords.Purge) &&
        card.DeckVersion is { } original && card.Owner.Deck.Cards.Contains(original) ? original : null;

    // Power cards otherwise fly to the player before the deck changes. Preserve
    // the native flight lifetime and restore the view before it can be reused.
    [HarmonyPatch(typeof(NCardFlyPowerVfx), nameof(NCardFlyPowerVfx.PlayAnim))]
    private static class PowerFlight
    {
        private static void Prefix(NCardFlyPowerVfx __instance)
        {
            var view = __instance.CardNode;
            if (view?.Model is not PippiCard card || !LocalContext.IsMe(card.Owner) ||
                PurgeSource(card) is not { } original || Pending.TryGetValue(card, out _)) return;
            Track(card, PileType.Play, original);
            if (!Pending.TryGetValue(card, out _)) return;
            __instance.Visible = false;
            bool previous = view.Visible;
            view.Hide();
            view.TreeExiting += Restore;
            void Restore()
            {
                view.TreeExiting -= Restore;
                view.Visible = previous;
            }
        }
    }

    [HarmonyPatch(typeof(Hook), nameof(Hook.BeforeCardPlayed))]
    private static class Before
    {
        private static void Prefix(CardPlay cardPlay)
        {
            var card = cardPlay.Card;
            if (cardPlay.ResultPile == PileType.None && !Pending.TryGetValue(card, out _) &&
                PurgeSource(card) is { } original)
                Track(card, PileType.Play, original);
        }
    }

    [HarmonyPatch(typeof(Hook), nameof(Hook.AfterCardPlayed))]
    private static class Played
    {
        private static void Prefix(CardPlay cardPlay)
        {
            var card = cardPlay.Card;
            if (card.IsDupe || cardPlay.ResultPile != PileType.None || Pending.TryGetValue(card, out _)) return;
            if (card is PippiCard && card.Keywords.Contains(PippiCard.Delete))
                Track(card, PileType.Play);
        }
    }

    [HarmonyPatch(typeof(Hook), nameof(Hook.AfterCardChangedPiles))]
    private static class Moved
    {
        private static void Prefix(CardModel card, PileType oldPile)
        {
            if (!Pending.TryGetValue(card, out var ticket)) return;
            if (oldPile == ticket.Source) TryShow(card, null, null);
            Pending.Remove(card);
        }
    }

    // A single offscreen draw preserves the actual portrait, border, upgrade
    // and localized text without taking the hand's NCard or reading GPU pixels.
    private static Texture2D CardFace(Node2D fx, CardModel card)
    {
        var viewport = new SubViewport
        {
            Size = new Vector2I(532, 704), TransparentBg = true, Disable3D = true,
            RenderTargetUpdateMode = SubViewport.UpdateMode.Once, GuiDisableInput = true
        };
        fx.AddChild(viewport);
        var view = NCard.Create(card) ?? throw new InvalidOperationException("Missing card view");
        viewport.AddChild(view);
        view.Scale = Vector2.One * 1.5f;
        view.Position = (Vector2)viewport.Size * .5f;
        view.UpdateVisuals(PileType.Hand, CardPreviewMode.Normal);
        return viewport.GetTexture();
    }

    internal static void TryShow(CardModel card, Control? effect, Vector2? position)
    {
        if (!Pending.TryGetValue(card, out var ticket) || card.Pile != null ||
            NCombatRoom.Instance?.Ui is not { } ui || !ui.IsInsideTree()) return;
        Pending.Remove(card);
        Node2D? fx = null;
        try
        {
            // Only the actual removal of this exact deck card warrants deck.remove().
            bool purge = ticket.Original != null;
            if (purge && card.Owner.Deck.Cards.Contains(ticket.Original!)) return;
            bool song = !purge && Ancients.RankedGifts.Chart(card);
            const string dir = "res://Pippi/scenes/vfx/";
            PackedScene scene;
            if (purge) scene = purgeScene ??= ResourceLoader.Load<PackedScene>(dir + "purge.tscn");
            else if (song) scene = songScene ??= ResourceLoader.Load<PackedScene>(dir + "song_delete.tscn");
            else scene = commandScene ??= ResourceLoader.Load<PackedScene>(dir + "command_delete.tscn");
            if (scene == null) return;
            fx = scene.Instantiate<Node2D>();
            if (!fx.HasMethod("begin")) { fx.Free(); return; }
            var previous = ui.GetNodeOrNull<Node2D>("PippiSongDelete");
            // A second removal in the same action must not cut off the first one.
            if (previous != null) previous.Name = "ClosingSongDelete" + previous.GetInstanceId();
            fx.Name = "PippiSongDelete";
            ui.AddChild(fx);
            var speed = SaveManager.Instance.PrefsSave.FastMode;
            var rate = speed == FastModeType.Instant ? 2.35f : speed == FastModeType.Fast ? 1.45f : 1f;
            var start = position ?? ticket.Center ?? ui.GetGlobalRect().GetCenter();
            if (previous != null && previous.GlobalPosition.DistanceTo(start) < 110f)
                start += new Vector2(start.X > ui.GetGlobalRect().GetCenter().X ? -240f : 240f, 32f);
            var bus = BeatmapSfxBus.GetOrCreate();
            if (song)
            {
                var tex = ResourceLoader.Load<Texture2D>(ticket.Portrait);
                if (tex == null) { fx.QueueFree(); return; }
                fx.Call("begin", System.IO.Path.GetFileNameWithoutExtension(ticket.Portrait), ticket.Name,
                    tex, start, bus, rate, Random.Shared.Next(), previous != null);
            }
            else
            {
                var deck = purge ? NRun.Instance?.GlobalUi?.TopBar?.Deck : null;
                var mark = deck?.IsVisibleInTree() == true ? deck.GetGlobalRect().GetCenter() : Vector2.Zero;
                fx.Call("begin", CardFace(fx, card), ticket.Name, start, mark, bus, rate, previous != null);
            }
            // Only hide the disposable native container. The native code still
            // owns the original card and all completion and pool callbacks.
            if (effect is NCardExhaustVfx native)
            {
                native.TreeEntered += () =>
                {
                    if (!song) { native.Visible = false; return; }
                    float duration = speed == FastModeType.Normal ? .14f : .08f;
                    var tween = native.CreateTween().SetParallel();
                    tween.TweenProperty(native, "modulate:a", 0f, duration);
                    tween.TweenProperty(native, "scale", new Vector2(1.25f, .36f), duration)
                        .SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.In);
                };
            }
        }
        catch (Exception ex)
        {
            if (GodotObject.IsInstanceValid(fx)) fx!.QueueFree();
            MainFile.Logger.Warn($"Card deletion unavailable: {ex.Message}");
        }
    }
}
