using System.Runtime.CompilerServices;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Cards;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Nodes.Vfx.Cards;
using MegaCrit.Sts2.Core.Saves;
using MegaCrit.Sts2.Core.Settings;
using Pippi.PippiCode.Cards;
using Pippi.PippiCode.Act4;

namespace Pippi.PippiCode.Character;

// A play may resolve multiple times. Only the final movement out of Play
// consumes the ticket. Only Pitting can explicitly arm a removal from Hand.
internal static class SongDeletion
{
    private sealed record Ticket(PileType Source, bool Vanish, string Name, string Portrait, Vector2? Center);
    private static readonly ConditionalWeakTable<CardModel,Ticket> Pending=new();
    private static PackedScene? scene;

    internal static void Track(CardModel card, PileType source, bool vanish)
    {
        if (NCombatRoom.Instance == null || !LocalContext.IsMe(card.Owner)) return;
        try
        {
            var view=NCard.FindOnTable(card,source);
            Pending.AddOrUpdate(card,new Ticket(source,vanish,card.Title,card.PortraitPath,view?.GlobalPosition));
        }
        catch (Exception ex) { MainFile.Logger.Warn($"Song card unavailable: {ex.Message}"); }
    }

    [HarmonyPatch(typeof(Hook),nameof(Hook.AfterCardPlayed))]
    private static class Played
    {
        private static void Prefix(CardPlay cardPlay)
        {
            var card=cardPlay.Card;
            if (card.IsDupe || cardPlay.ResultPile is not (PileType.None or PileType.Exhaust)) return;
            bool vanish=cardPlay.ResultPile==PileType.None;
            if (card is PippiCard p && p.Keywords.Contains(PippiCard.Delete) && p.Light==vanish ||
                vanish && cardPlay.Player.GetRelic<BanchoKick>()?.IsDeleting(card)==true)
                Track(card,PileType.Play,vanish);
        }
    }

    [HarmonyPatch(typeof(Hook),nameof(Hook.AfterCardChangedPiles))]
    private static class Moved
    {
        private static void Prefix(CardModel card, PileType oldPile)
        {
            if (!Pending.TryGetValue(card,out var ticket)) return;
            if (oldPile==ticket.Source) TryShow(card,null,null);
            Pending.Remove(card);
        }
    }

    internal static void TryShow(CardModel card, Control? effect, Vector2? position)
    {
        if (!Pending.TryGetValue(card,out var ticket) ||
            (card.Pile?.Type ?? PileType.None) != (ticket.Vanish ? PileType.None : PileType.Exhaust) ||
            NCombatRoom.Instance?.Ui is not { } ui || !ui.IsInsideTree()) return;
        Pending.Remove(card);
        Node2D? fx=null;
        try
        {
            scene ??= ResourceLoader.Load<PackedScene>("res://Pippi/scenes/vfx/song_delete.tscn");
            if (scene == null || !ResourceLoader.Exists(ticket.Portrait)) return;
            var tex=ResourceLoader.Load<Texture2D>(ticket.Portrait);
            if (tex==null) return;
            // During Auto, replace only the presentation. Never queue or delay an action.
            var previous=ui.GetNodeOrNull<Node2D>("PippiSongDelete");
            fx=scene.Instantiate<Node2D>();
            if (!fx.HasMethod("begin")) { fx.Free(); return; }
            if (previous!=null) { previous.Name="ClosingSongDelete"; previous.QueueFree(); }
            fx.Name="PippiSongDelete";
            ui.AddChild(fx);
            var speed=SaveManager.Instance.PrefsSave.FastMode;
            var start=position ?? ticket.Center ?? ui.GetGlobalRect().GetCenter();
            var end=ui.ExhaustPile.GetGlobalRect().GetCenter();
            fx.Call("begin", System.IO.Path.GetFileNameWithoutExtension(ticket.Portrait), ticket.Name, tex,
                start, end, ticket.Vanish, BeatmapSfxBus.GetOrCreate(),
                speed==FastModeType.Instant ? 2.35f : speed==FastModeType.Fast ? 1.45f : 1f,
                Random.Shared.Next(), previous!=null);
            // Animate the disposable native VFX container. Its original card,
            // pool ownership and completion callbacks stay entirely native.
            if (effect is NCardExhaustVfx native)
            {
                float duration=speed==FastModeType.Normal ? .14f : .08f;
                native.TreeEntered += () =>
                {
                    var tween=native.CreateTween();
                    tween.SetParallel();
                    tween.TweenProperty(native,"modulate:a",0f,duration);
                    tween.TweenProperty(native,"scale",new Vector2(1.25f,.36f),duration)
                        .SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.In);
                };
            }
        }
        catch (Exception ex)
        {
            if (GodotObject.IsInstanceValid(fx)) fx!.QueueFree();
            MainFile.Logger.Warn($"Song deletion unavailable: {ex.Message}");
        }
    }
}
