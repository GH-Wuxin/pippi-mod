using System.Runtime.CompilerServices;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Map;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Cards;
using MegaCrit.Sts2.Core.Nodes.Cards;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Nodes.Screens;
using MegaCrit.Sts2.Core.Nodes.Screens.Map;
using MegaCrit.Sts2.Core.Random;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Saves.Runs;
using MegaCrit.Sts2.Core.ValueProps;
using Pippi.PippiCode.Progression;
using Pippi.PippiCode.Progression.Events;

namespace Pippi.PippiCode.Ancients;

public sealed partial class FreshBox
{
    [SavedProperty] public int PippiKeptKind { get; set; }
    private static readonly CardType[] Types = [CardType.Attack, CardType.Skill, CardType.Power];
    internal CardType KeptType => PippiKeptKind is >= 1 and <= 3 ? Types[PippiKeptKind - 1] : default;

    private async Task PickType()
    {
        var pool = Owner.Character.CardPool.AllCards;
        var examples = Types.Select(t => Owner.RunState.CreateCard(pool.First(c => c.Type == t), Owner)).ToArray();
        try
        {
            var prompt = new LocString("relics", Id.Entry + ".typePrompt");
            var choice = (await CardSelectCmd.FromSimpleGrid(new BlockingPlayerChoiceContext(), examples, Owner,
                new CardSelectorPrefs(prompt, 1))).SingleOrDefault();
            if (choice != null) PippiKeptKind = Array.IndexOf(Types, choice.Type) + 1;
        }
        finally
        {
            foreach (var example in examples) Owner.RunState.RemoveCard(example);
        }
    }
}

public sealed partial class CatcherPlatter
{
    private sealed record Fruit(string Icon, Color Tint);
    private static readonly Fruit[] Fruits =
    [
        new("fruit_apple", new Color("ff8058")),
        new("fruit_grape", new Color("bd92ff")),
        new("fruit_cherry", new Color("ff659e"))
    ];
    private static readonly ConditionalWeakTable<CardModel, Fruit> Markers = new();
    private bool _assigned;

    public override bool HasUponPickupEffect => Reworked;

    public override Task AfterObtained() => Reworked
        ? DeckPreview.Add(Owner.RunState.CreateCard(ModelDb.Card<AscendersBane>(), Owner))
        : Task.CompletedTask;

    public override Task BeforeCombatStartLate()
    {
        if (!Reworked || _assigned || IsMelted) return Task.CompletedTask;
        _assigned = true;
        var rng = Owner.RunState.Rng.CombatCardGeneration;
        var cards = CardPile.GetCards(Owner, PileType.Draw, PileType.Hand)
            .Where(c => c.Type is CardType.Attack or CardType.Skill or CardType.Power &&
                !c.Keywords.Contains(CardKeyword.Unplayable));
        foreach (var card in RankedGifts.Draw(cards, rng, 6))
            Markers.AddOrUpdate(card, Fruits[rng.NextInt(Fruits.Length)]);
        return Task.CompletedTask;
    }

    internal static string? FruitIcon(CardModel? card)
    {
        if (card == null) return null;
        if (InspectionSources.TryGetValue(card, out var source)) card = source;
        return Markers.TryGetValue(card, out var fruit) ? fruit.Icon : null;
    }

    // Inspect uses a fresh clone for each upgrade toggle. Only the live card owns the reward.
    private static readonly ConditionalWeakTable<CardModel, CardModel> InspectionSources = new();

    [HarmonyPatch(typeof(NCard), nameof(NCard.UpdateVisuals))]
    private static class InspectFruit
    {
        private static readonly AccessTools.FieldRef<NInspectCardScreen, List<CardModel>?> Cards =
            AccessTools.FieldRefAccess<NInspectCardScreen, List<CardModel>?>("_cards");
        private static readonly AccessTools.FieldRef<NInspectCardScreen, int> Index =
            AccessTools.FieldRefAccess<NInspectCardScreen, int>("_index");

        private static void Prefix(NCard __instance)
        {
            if (__instance.GetParent() is not NInspectCardScreen screen || __instance.Model is not { } copy ||
                Cards(screen) is not { } cards || (uint)Index(screen) >= (uint)cards.Count) return;
            var source = cards[Index(screen)];
            if (Markers.TryGetValue(source, out _)) InspectionSources.AddOrUpdate(copy, source);
        }
    }

    // Decorate only the combat instance, without modifying its keywords or permanent enchantment.
    [HarmonyPatch]
    private static class FruitText
    {
        private static IEnumerable<System.Reflection.MethodBase> TargetMethods() =>
            typeof(CardModel).GetMethods().Where(m => m.Name is
                nameof(CardModel.GetDescriptionForPile) or nameof(CardModel.GetDescriptionForUpgradePreview));

        private static void Postfix(CardModel __instance, ref string __result)
        {
            if (FruitIcon(__instance) is not { } icon) return;
            string line = new LocString("relics", "PIPPI-CATCHER_PLATTER." + icon).GetFormattedText();
            __result = string.IsNullOrEmpty(__result) ? line : __result + "\n" + line;
        }
    }

    public override async Task AfterCardPlayed(PlayerChoiceContext context, CardPlay play)
    {
        var card = play.Card;
        if (!Reworked || card.Owner != Owner || IsMelted || !Markers.TryGetValue(card, out var fruit)) return;
        Markers.Remove(card);
        FruitDisplay.Catch(card, fruit.Icon, fruit.Tint);
        Flash();
        if (fruit == Fruits[0]) await PlayerCmd.GainEnergy(1, Owner);
        else if (fruit == Fruits[1]) await CardPileCmd.Draw(context, 2, Owner);
        else await CreatureCmd.GainBlock(Owner.Creature, 8, ValueProp.Unpowered, null);
    }
}

public sealed class FruitBasket : YuzuRelic
{
    private bool _used;
    public override Task BeforeCombatStart()
    {
        _used = false;
        return Task.CompletedTask;
    }

    public override async Task BeforeHandDraw(Player player, PlayerChoiceContext context, ICombatState combatState)
    {
        if (!Reworked || IsMelted || Owner != player || _used) return;
        _used = true;
        var history = RoomEventProgress.Get(Owner).Favorites.SelectMany(f => f.Cards).Where(c => !c.Taken).ToArray();
        if (history.Length == 0) return;
        var choice = Owner.RunState.Rng.CombatCardGeneration.NextItem(history)!;
        var card = CardModel.FromSerializable(choice.Card);
        combatState.AddCard(card, Owner);
        card.EnergyCost.SetThisTurn(0);
        card.SetStarCostThisTurn(0);
        Flash();
        await CardPileCmd.AddGeneratedCardToCombat(card, PileType.Hand, Owner);
    }
}

public sealed partial class Harvest
{
    [SavedProperty] public int PippiBerryAct { get; set; } = -1;
    [SavedProperty] public int[] PippiBerryRooms { get; set; } = [];
    [SavedProperty] public int PippiBerries { get; set; }

    public override bool HasUponPickupEffect => Reworked;
    public override bool ShowCounter => Reworked && PippiBerryAct == Owner.RunState.CurrentActIndex;
    public override int DisplayAmount => PippiBerries % 3;

    private static int Key(MapCoord c) => c.row * 100 + c.col;
    internal bool Marked(MapCoord c) => Reworked && !IsMelted &&
        Owner.RunState.CurrentActIndex == PippiBerryAct && PippiBerryRooms.Contains(Key(c));

    public override Task AfterObtained()
    {
        if (Reworked)
        {
            PippiBerryAct = Owner.RunState.CurrentActIndex;
            Plant(Owner.RunState.Map);
        }
        return Task.CompletedTask;
    }

    public override ActMap ModifyGeneratedMapLate(IRunState runState, ActMap map, int actIndex)
    {
        if (Reworked && actIndex == PippiBerryAct) Plant(map);
        return map;
    }

    private void Plant(ActMap? map)
    {
        if (map == null || PippiBerryRooms.Length > 0 || PippiBerries > 0) return;
        var candidates = map.GetAllMapPoints().Where(p => p.coord.row > (Owner.RunState.CurrentMapCoord?.row ?? 0)
            && p.PointType is not (MapPointType.Unassigned or MapPointType.Boss or MapPointType.Ancient))
            .Select(p => Key(p.coord)).Distinct().Order().ToList();
        PippiBerryRooms = RankedGifts.Draw(candidates, new Rng(Owner, Id), 12).ToArray();
    }

    public override async Task AfterRoomEntered(AbstractRoom room)
    {
        if (Owner.RunState.CurrentMapCoord is not { } coord || !Marked(coord)) return;
        PippiBerryRooms = PippiBerryRooms.Where(k => k != Key(coord)).ToArray();
        PippiBerries++;
        Flash();
        InvokeDisplayAmountChanged();
        if (PippiBerries % 3 == 0)
            await RankedGifts.GiveRareRelic(Owner);
    }
}

internal static class FruitDisplay
{
    private const float CardFruitSize = 60f;
    // The card body is centered at the origin. Let the fruit rest on the top rim.
    private static readonly Vector2 CardFruitPosition = new(-CardFruitSize / 2,
        -NCard.defaultSize.Y / 2 - CardFruitSize + 10f);

    internal static void Catch(CardModel card, string icon, Color tint)
    {
        Node2D? burst = null;
        try
        {
            if (!LocalContext.IsMe(card.Owner) || NCombatRoom.Instance?.Ui is not { } ui || !ui.IsInsideTree()) return;
            // The played card can leave the table before the last frame of the effect.
            var face = NCard.FindOnTable(card, PileType.Hand);
            var marker = face?.Body?.GetNodeOrNull<TextureRect>("PippiFruit");
            var texture = marker?.Texture ?? GD.Load<Texture2D>($"res://Pippi/images/ui/{icon}.png");
            if (texture == null) return;
            Vector2 origin = marker is { Visible: true } && marker.IsVisibleInTree()
                ? ui.GetGlobalTransformWithCanvas().AffineInverse() *
                    (marker.GetGlobalTransformWithCanvas() * (marker.Size * .5f))
                : ui.Size * new Vector2(.5f, .6f);
            marker?.Hide();
            burst = new Node2D { Name = "PippiFruitCatch", Position = origin, ZIndex = 50 };
            ui.AddChild(burst);
            var scale = Vector2.One * (CardFruitSize / Math.Max(texture.GetWidth(), texture.GetHeight()));
            var sprite = new Sprite2D { Texture = texture, Scale = scale };
            burst.AddChild(sprite);
            var tween = burst.CreateTween().SetParallel().SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);
            tween.TweenProperty(sprite, "position:y", -46f, .24);
            tween.TweenProperty(sprite, "scale", scale * 1.23f, .10);
            tween.TweenProperty(sprite, "scale", Vector2.Zero, .16).SetDelay(.11).SetEase(Tween.EaseType.In);
            tween.TweenProperty(sprite, "modulate:a", 0f, .09).SetDelay(.19);
            for (int i = 0; i < 6; i++)
            {
                var dir = Vector2.Up.Rotated(Mathf.Tau * (i + .25f) / 6);
                var spark = new Polygon2D
                {
                    Polygon = [new(0, -10), new(4, 0), new(0, 10), new(-4, 0)],
                    Color = i % 2 == 0 ? tint : tint.Lightened(.65f),
                    Position = Vector2.Up * 39f + dir * 12f, Rotation = dir.Angle() + Mathf.Pi / 2,
                    Scale = Vector2.Zero
                };
                burst.AddChild(spark);
                tween.TweenProperty(spark, "position", spark.Position + dir * (i % 2 == 0 ? 53 : 39), .23).SetDelay(.13);
                tween.TweenProperty(spark, "scale", Vector2.One, .07).SetDelay(.13);
                tween.TweenProperty(spark, "scale", Vector2.Zero, .17).SetDelay(.21);
            }
            tween.Chain().TweenCallback(Callable.From(burst.QueueFree));
            if (face?.Model == card && face.IsInsideTree())
                face.UpdateVisuals(face.DisplayingPile, CardPreviewMode.Normal);
        }
        catch (Exception ex)
        {
            burst?.QueueFree();
            MainFile.Logger.Warn($"Fruit effect unavailable: {ex.Message}");
        }
    }

    private static void Set(Node parent, string? icon, Vector2 position, float size, int zIndex = 0)
    {
        if (icon == null && !parent.HasMeta("pippi_fruit")) return;
        var marker = parent.GetNodeOrNull<TextureRect>("PippiFruit");
        if (icon == null)
        {
            marker?.Hide();
            return;
        }
        if (marker == null)
        {
            marker = new TextureRect
            {
                Name = "PippiFruit", MouseFilter = Control.MouseFilterEnum.Ignore,
                ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
                Size = Vector2.One * size, Position = position, ZIndex = zIndex
            };
            parent.AddChild(marker);
            parent.SetMeta("pippi_fruit", true);
        }
        marker.Texture = GD.Load<Texture2D>($"res://Pippi/images/ui/{icon}.png");
        marker.Show();
    }

    [HarmonyPatch(typeof(NCard), nameof(NCard.UpdateVisuals))]
    private static class CardFruit
    {
        private static void Postfix(NCard __instance)
        {
            if (__instance.Body is { } body)
                Set(body, CatcherPlatter.FruitIcon(__instance.Model), CardFruitPosition, CardFruitSize);
        }
    }

    [HarmonyPatch(typeof(NMapScreen), nameof(NMapScreen.Open))]
    private static class MapFruit
    {
        private static void Postfix(RunState ____runState, Dictionary<MapCoord, NMapPoint> ____mapPointDictionary)
        {
            var harvest = LocalContext.GetMe(____runState)?.GetRelic<Harvest>();
            if (harvest == null) return;
            foreach (var (coord, node) in ____mapPointDictionary)
                Set(node, harvest.Marked(coord) ? "strawberry_marker" : null, new Vector2(9, -49), 43, zIndex: 2);
        }
    }
}
