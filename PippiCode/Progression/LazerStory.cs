using System.Runtime.CompilerServices;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.addons.mega_text;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Exceptions;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Multiplayer.Game;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Nodes.Screens.Shops;
using MegaCrit.Sts2.Core.Nodes.Vfx;
using MegaCrit.Sts2.Core.Nodes.Vfx.Utilities;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Saves;
using Pippi.PippiCode.Act4;
using PippiCharacter = Pippi.PippiCode.Character.Pippi;

namespace Pippi.PippiCode.Progression;

// Seeing a shop is a local UI choice. Never put it in the synchronized run or
// advance combat RNG. Two clients may close the same shop at different times.
[HarmonyPatch]
internal static class LazerStory
{
    private const string Exchange = "PippiShopExchange";
    private static readonly ConditionalWeakTable<RunState, History> Visits = new();
    private static readonly AccessTools.FieldRef<SaveManager, ISaveStore> Store =
        AccessTools.FieldRefAccess<SaveManager, ISaveStore>("_saveStore");
    private static readonly AccessTools.FieldRef<RunManager, long> RunStart =
        AccessTools.FieldRefAccess<RunManager, long>("_startTime");

    private sealed class History
    {
        internal int Shops, Fires;
        internal bool FirstPair;
        internal readonly HashSet<string> Reactions = [];
        private readonly string _id;
        private readonly string? _path;

        internal History(RunState run)
        {
            var manager = RunManager.Instance;
            _id = $"{RunStart(manager)}-{run.Rng.Seed}";
            var saves = SaveManager.Instance;
            if (!manager.ShouldSave || !saves.IsProfileInitialized || manager.NetService?.Type == NetGameType.Replay)
                return;
            string slot = run.Players.Count > 1 ? "party" : "solo";
            _path = $"{UserDataPathProvider.GetProfileDir(saves.CurrentProfileId)}/saves/pippi_story_{slot}.cfg";
            try
            {
                var store = Store(saves);
                if (!store.FileExists(_path) || store.ReadFile(_path) is not { } text) return;
                var file = new ConfigFile();
                if (file.Parse(text) != Error.Ok || file.GetValue("run", "id", "").AsString() != _id) return;
                Shops = file.GetValue("run", "shops", 0).AsInt32();
                Fires = file.GetValue("run", "fires", 0).AsInt32();
                FirstPair = file.GetValue("run", "first_pair", false).AsBool();
            }
            catch (Exception ex) when (ex is SaveException or IOException or UnauthorizedAccessException)
            {
                MainFile.Logger.Warn($"Reading Pippi dialogue progress failed. {ex.Message}");
            }
        }

        internal void Save()
        {
            if (_path == null) return;
            var file = new ConfigFile();
            file.SetValue("run", "id", _id);
            file.SetValue("run", "shops", Shops);
            file.SetValue("run", "fires", Fires);
            file.SetValue("run", "first_pair", FirstPair);
            try { Store(SaveManager.Instance).WriteFile(_path, file.EncodeToText()); }
            catch (Exception ex) when (ex is SaveException or IOException or UnauthorizedAccessException)
            {
                MainFile.Logger.Warn($"Saving Pippi dialogue progress failed. {ex.Message}");
            }
        }
    }

    private static string Line(string key) => new LocString("events", "PIPPI_STORY." + key).GetFormattedText();

    private static bool IsLocalPippi(Player? player) =>
        player is { Character: PippiCharacter } && LocalContext.IsMe(player);

    private static RunState? Current()
    {
        var run = RunManager.Instance.DebugOnlyGetState();
        return run is { CurrentActIndex: >= 0 and < 4 } && FourthActRoute.Eligible(run) ? run : null;
    }

    [HarmonyPostfix, HarmonyPatch(typeof(NRestSiteRoom), nameof(NRestSiteRoom._Ready))]
    private static void Camp(NRestSiteRoom __instance)
    {
        if (Current() is not { } run) return;
        var actor = __instance.Characters.FirstOrDefault(c => IsLocalPippi(c.Player))
            ?? __instance.Characters.FirstOrDefault(c => c.Player.Character is PippiCharacter);
        if (actor == null) return;
        var history = Visits.GetValue(run, r => new History(r));
        int act = run.CurrentActIndex, bit = 1 << act;
        if ((history.Fires & bit) != 0) return;
        var cue = __instance.CreateTween();
        cue.TweenInterval(.45);
        cue.TweenCallback(Callable.From(() =>
        {
            if (!actor.IsInsideTree() || (history.Fires & bit) != 0) return;
            var box = actor.Hitbox.GetGlobalRect().Abs();
            var room = __instance.GetGlobalRect();
            bool left = box.GetCenter().X < room.GetCenter().X;
            // Keep the tail near the head and leave the central rest options clear.
            float x = box.GetCenter().X + (left ? -113 : 113);
            x = Mathf.Clamp(x, room.Position.X + (left ? 258 : 106), room.End.X - (left ? 106 : 258));
            var pos = new Vector2(x, box.Position.Y + 59);
            var bubble = NSpeechBubbleVfx.Create(Line($"CAMP.{act + 1}"), left ? DialogueSide.Right : DialogueSide.Left,
                pos, 3.8, actor.Player.Character.SpeechBubbleColor);
            if (bubble == null) return;
            bubble.Name = "PippiCampLine";
            __instance.AddChild(bubble);
            PassThrough(bubble);
            history.Fires |= bit;
            history.Save();
        }));
    }

    [HarmonyPrefix, HarmonyPatch(typeof(NMerchantDialogue), nameof(NMerchantDialogue.ShowOnInventoryOpen))]
    private static bool Greet(NMerchantDialogue __instance)
    {
        if (NMerchantRoom.Instance is not NStandardMerchantRoom room) return true;
        // The reply bubble belongs to the shopper. Only the camp has a separate actor for each teammate.
        var inv = room.Inventory;
        if (!inv.IsOpen || !inv.IsAncestorOf(__instance) || !IsLocalPippi(inv.Inventory?.Player) ||
            Current() is not { } run) return true;
        var history = Visits.GetValue(run, r => new History(r));
        int act = run.CurrentActIndex, bit = 1 << act;
        if ((history.Shops & bit) != 0) return true;
        if (inv.HasNode(Exchange)) return false;
        var layer = new Node2D { Name = Exchange };
        inv.AddChild(layer);
        var slots = inv.GetNode<Control>("%SlotsContainer");
        float centre = slots.Position.X + slots.Size.X / 2;
        string prefix = $"SHOP.{act + 1}.{history.Shops & (bit - 1)}.";
        int first = act == 0 && history.FirstPair ? 2 : 0;
        int count = act == 0 ? 4 : 2;
        var sequence = layer.CreateTween();

        // A pair only counts once its reply has appeared. A quick exit can
        // resume the unfinished pair, without promising a replay off screen.
        for (int i = first; i < count; i += 2)
        {
            int pair = i;
            bool last = pair + 2 == count;
            sequence.TweenCallback(Callable.From(() =>
            {
                if (!inv.IsOpen) return;
                ShelfBubble(layer, Line(prefix + pair), new Vector2(centre - 515, 150), false, last ? 6.3 : 3.6);
            }));
            sequence.TweenInterval(1.55);
            sequence.TweenCallback(Callable.From(() =>
            {
                if (!inv.IsOpen) return;
                ShelfBubble(layer, Line(prefix + (pair + 1)), new Vector2(centre + 91, inv.Size.Y - 81), true, last ? 4.75 : 3.5);
            }));
            sequence.TweenInterval(.75);
            sequence.TweenCallback(Callable.From(() =>
            {
                if (!inv.IsOpen) return;
                if (last) history.Shops |= bit;
                else history.FirstPair = true;
                history.Save();
            }));
            sequence.TweenInterval(last ? 4.15 : 1.4);
        }
        sequence.TweenCallback(Callable.From(layer.QueueFree));
        return false;
    }

    [HarmonyPrefix, HarmonyPatch(typeof(NMerchantInventory), nameof(NMerchantInventory.Close))]
    private static void Close(NMerchantInventory __instance)
    {
        if (__instance.GetNodeOrNull<Node2D>(Exchange) is not { } layer) return;
        layer.Hide();
        __instance.RemoveChild(layer);
        layer.QueueFree();
    }

    internal static void Relic(Player player, string relic)
    {
        if (!IsLocalPippi(player) ||
            Current() is not { } run || NRun.Instance?.GlobalUi is not { } ui || !ui.IsInsideTree()) return;
        int act = run.CurrentActIndex + 1;
        string key = relic == "LAZER" ? $"LAZER.{act}" : relic;
        if (!Visits.GetValue(run, r => new History(r)).Reactions.Add(key)) return;
        const string name = "PippiRelicReaction";
        if (ui.GetNodeOrNull<Node2D>(name) is { } previous)
        {
            previous.Hide();
            ui.RemoveChild(previous);
            previous.QueueFree();
        }
        var layer = new Node2D { Name = name };
        ui.AddChild(layer);
        var size = ui.GetViewport().GetVisibleRect().Size;
        ShelfBubble(layer, Line("RELIC." + key), new Vector2(size.X * .23f, size.Y - 84), true, 3.3);
        var life = layer.CreateTween();
        life.TweenInterval(3.6);
        life.TweenCallback(Callable.From(layer.QueueFree));
    }

    private static void PassThrough(Control bubble)
    {
        bubble.MouseFilter = Control.MouseFilterEnum.Ignore;
        foreach (var child in bubble.FindChildren("*", "Control", true, false).OfType<Control>())
            child.MouseFilter = Control.MouseFilterEnum.Ignore;
    }

    private static void ShelfBubble(Node2D layer, string text, Vector2 pos, bool reply, double duration)
    {
        var speech = NSpeechBubbleVfx.Create(text, default, Vector2.Zero, duration);
        if (speech == null) return;
        speech.Name = reply ? "PippiReply" : "MerchantLine";
        layer.AddChild(speech);
        PassThrough(speech);
        var sprite = speech.GetNode<Sprite2D>("%Bubble");
        var shadow = speech.GetNode<Sprite2D>("%Shadow");
        var label = speech.GetNode<MegaRichTextLabel>("%Text");
        var mat = (ShaderMaterial)sprite.Material.Duplicate();
        sprite.Material = mat;
        mat.SetShaderParameter("h", reply ? .41f : 1f);
        mat.SetShaderParameter("s", reply ? 2.2f : 1.2f);
        mat.SetShaderParameter("v", reply ? .48f : .4f);
        sprite.FlipV = shadow.FlipV = !reply;
        sprite.Position = Vector2.Zero;
        var scale = new Vector2(reply ? 1.68f : 1.58f, .77f);
        speech.Scale = scale;
        label.MaxFontSize = 26;
        label.Scale = Vector2.One / scale;
        label.Size = new(280 * scale.X, 110);
        label.Position = new Vector2(-label.Size.X / 2, (reply ? -15 : 14) - label.Size.Y / 2) / scale;
        speech.Position = pos;
        speech.CreateTween().TweenProperty(speech, "position:y", pos.Y, .42)
            .From(pos.Y + (reply ? 150 : -78)).SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.Out);
    }
}
