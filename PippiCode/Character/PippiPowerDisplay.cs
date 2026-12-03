using System.Reflection;
using System.Runtime.CompilerServices;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Nodes.Cards;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Nodes.Vfx;
using MegaCrit.Sts2.Core.TestSupport;
using Pippi.PippiCode.Cards;
using Pippi.PippiCode.Powers;
using Pippi.PippiCode.Progression;

namespace Pippi.PippiCode.Character;

// The order is shared with pippi_power_poses.gd.
internal enum PowerStyle
{
    BurningHeart = 1, Burst, BpFifty, SlashAlt, RestSlider, KeySequence, BackhandFlick, Supporter, ComboBreak, AiNoSukima,
    Autopilot, Composure, Easy, HalfTime, Hidden, ModForm, Nightcore, NumberOne, Perfect, PpRework, SeeYouNextTime,
    SpunOut, SuddenDeath, FreedomDive, BlueZenith, GalaxyCollapse, Harumachi, Vibro
}

internal enum PowerBeat { Trigger = 1, Spent, Draw, Energy, Reward, Rescue, Select, Input }

internal sealed class PippiPowerDisplay
{
    private const string ScenePath = MainFile.ResPath + "/scenes/vfx/pippi_power_stage.tscn";
    private static readonly ConditionalWeakTable<Creature, PippiPowerDisplay> Displays = new();
    private static readonly ConditionalWeakTable<Player, Control> WalletRows = new();
    private static readonly ConditionalWeakTable<PowerModel, NPower> Icons = new();
    private static readonly AsyncLocal<Acquisition?> Current = new();
    private static readonly Dictionary<Type, PowerStyle> Styles = new()
    {
        [typeof(BurningHeart)] = PowerStyle.BurningHeart,
        [typeof(Burst)] = PowerStyle.Burst,
        [typeof(BpFifty)] = PowerStyle.BpFifty,
        [typeof(SlashAlt)] = PowerStyle.SlashAlt,
        [typeof(RestSlider)] = PowerStyle.RestSlider,
        [typeof(KeySequence)] = PowerStyle.KeySequence,
        [typeof(BackhandFlick)] = PowerStyle.BackhandFlick,
        [typeof(Supporter)] = PowerStyle.Supporter,
        [typeof(ComboBreak)] = PowerStyle.ComboBreak,
        [typeof(AiNoSukima)] = PowerStyle.AiNoSukima,
        [typeof(AutopilotMod)] = PowerStyle.Autopilot,
        [typeof(Composure)] = PowerStyle.Composure,
        [typeof(EasyMod)] = PowerStyle.Easy,
        [typeof(HalfTimeMod)] = PowerStyle.HalfTime,
        [typeof(HiddenMod)] = PowerStyle.Hidden,
        [typeof(ModForm)] = PowerStyle.ModForm,
        [typeof(NightcoreMod)] = PowerStyle.Nightcore,
        [typeof(NumberOne)] = PowerStyle.NumberOne,
        [typeof(PerfectMod)] = PowerStyle.Perfect,
        [typeof(PpRework)] = PowerStyle.PpRework,
        [typeof(SeeYouNextTime)] = PowerStyle.SeeYouNextTime,
        [typeof(SpunOutMod)] = PowerStyle.SpunOut,
        [typeof(SuddenDeathMod)] = PowerStyle.SuddenDeath,
        [typeof(FreedomDive)] = PowerStyle.FreedomDive,
        [typeof(BlueZenith)] = PowerStyle.BlueZenith,
        [typeof(GalaxyCollapse)] = PowerStyle.GalaxyCollapse,
        [typeof(HarumachiClover)] = PowerStyle.Harumachi,
        [typeof(Vibro)] = PowerStyle.Vibro
    };

    private readonly Creature _owner;
    private readonly Node2D _body;
    private readonly Node2D _stage;
    private readonly HashSet<PowerStyle> _applied = [];
    private Creature? _aim;
    private CardModel? _suddenDeathReplay;
    private int _restSliderLayers;

    private PippiPowerDisplay(Creature owner, Node2D body, Node2D stage)
    {
        _owner = owner;
        _body = body;
        _stage = stage;
        stage.Call("setup", body);
        if (owner.GetBackVfxContainer() is { } backLayer)
            stage.Call("set_back_layer", backLayer);
    }

    internal static bool Supports(CardPlay play) => !TestMode.IsOn &&
        play.Player.Character is Pippi && Styles.ContainsKey(play.Card.GetType()) &&
        play.Player.Creature.GetCreatureNode()?.Body is Node2D body && body.HasMethod("begin_power_card") &&
        ResourceLoader.Exists(ScenePath);

    internal static bool Holding(Node2D? body) => body is not null && GodotObject.IsInstanceValid(body) &&
        body.HasMethod("is_power_card_active") && body.Call("is_power_card_active").AsBool();

    internal static bool HasBlockMotion(Creature owner, CardPlay? play) =>
        play is not null && Current.Value is { } cast && cast.Owner == owner && cast.Card == play.Card &&
        (cast.Style == PowerStyle.Composure ||
         cast.Style is (PowerStyle.BurningHeart or PowerStyle.SlashAlt) &&
         Existing(owner)?._stage.HasMethod("guard") == true);

    private static PippiPowerDisplay? Existing(Creature owner) =>
        Displays.TryGetValue(owner, out var display) && GodotObject.IsInstanceValid(display._stage) &&
        !display._stage.IsQueuedForDeletion() && GodotObject.IsInstanceValid(display._body) ? display : null;

    private static PippiPowerDisplay? GetOrCreate(Creature owner)
    {
        if (TestMode.IsOn || owner.Player?.Character is not Pippi)
            return null;
        if (Existing(owner) is { } existing)
            return existing;
        if (owner.GetCreatureNode()?.Body is not Node2D body || !body.HasMethod("begin_power_card") ||
            owner.GetVfxContainer() is not { } layer || MakeLayer(layer) is not { } stage)
            return null;
        var display = new PippiPowerDisplay(owner, body, stage);
        Displays.Remove(owner);
        Displays.Add(owner, display);
        return display;
    }

    private static Node2D? MakeLayer(Node parent)
    {
        if (TestMode.IsOn || !GodotObject.IsInstanceValid(parent) || !ResourceLoader.Exists(ScenePath) ||
            GD.Load<PackedScene>(ScenePath) is not { } scene)
            return null;
        var layer = scene.Instantiate<Node2D>();
        layer.Name = "PippiPowerEffects";
        parent.AddChildSafely(layer);
        return layer;
    }

    internal static void AttachWallet(Player player, Control row)
    {
        WalletRows.Remove(player);
        WalletRows.Add(player, row);
        row.TreeExiting += () =>
        {
            if (WalletRows.TryGetValue(player, out var current) && current == row)
                WalletRows.Remove(player);
        };
    }

    private static Control? Wallet(Player player) =>
        WalletRows.TryGetValue(player, out var row) && GodotObject.IsInstanceValid(row) ? row : null;

    private static NPower? Icon(PowerModel? power) => power is not null && Icons.TryGetValue(power, out var icon) &&
        GodotObject.IsInstanceValid(icon) && icon.IsInsideTree() ? icon : null;

    private static Vector2 CanvasPoint(CanvasItem item, Vector2 point) => item.GetGlobalTransformWithCanvas() * point;
    private static Vector2 Center(Control control) => CanvasPoint(control, control.Size * 0.5f);
    private static Vector2 CreaturePoint(Creature creature)
    {
        var node = creature.GetCreatureNode() ?? NCombatRoom.Instance?.GetCreatureNodeIncludingDying(creature);
        return node is null ? Vector2.Zero : node.GetCanvasTransform() * node.VfxSpawnPosition;
    }

    internal static void Claim(Creature owner, PowerStyle style)
    {
        if (Current.Value is { } cast && cast.Owner == owner && cast.Style == style)
            cast.Light();
    }

    internal static void Refresh(Creature owner) => Existing(owner)?.UpdateMarks();

    internal static void BeginSuddenDeathReplay(Creature owner, CardModel card)
    {
        if (Existing(owner) is not { } display || !display._applied.Contains(PowerStyle.SuddenDeath))
            return;
        display._suddenDeathReplay = card;
        display._stage.Call("begin_sudden_replay");
        display.UpdateMarks();
    }

    internal static void EndSuddenDeathReplay(Creature owner, CardModel card)
    {
        if (Existing(owner) is { } display && ReferenceEquals(display._suddenDeathReplay, card))
            display._suddenDeathReplay = null;
    }

    internal static void ShowSuddenDeathReplayHit(Creature owner, CardModel? card, Creature target)
    {
        if (card is null || Existing(owner) is not { } display || !ReferenceEquals(display._suddenDeathReplay, card))
            return;
        Vector2 point = CreaturePoint(target);
        if (point != Vector2.Zero)
            display._stage.Call("sudden_contact", point);
    }

    internal static void Signal(Creature owner, PowerStyle style, PowerBeat beat = PowerBeat.Trigger,
        Creature? hit = null, int value = 1)
    {
        if (Existing(owner) is not { } display || !display._applied.Contains(style))
            return;
        var room = owner.Player is { } ownerPlayer && LocalContext.IsMe(ownerPlayer) ? NCombatRoom.Instance : null;
        Vector2 at = hit is not null ? CreaturePoint(hit) : Vector2.Zero;
        Control? control = beat switch
        {
            PowerBeat.Energy => room?.Ui?.EnergyCounterContainer,
            PowerBeat.Draw or PowerBeat.Select => room?.Ui?.Hand,
            _ => style switch
            {
                PowerStyle.SlashAlt or PowerStyle.FreedomDive or PowerStyle.AiNoSukima or PowerStyle.Vibro =>
                    Icon(owner.GetPower<BpmPower>()),
                PowerStyle.NumberOne => Icon(owner.GetPower<ComboPower>()),
                PowerStyle.BackhandFlick => room?.Ui?.DiscardPile,
                PowerStyle.BpFifty or PowerStyle.Supporter or PowerStyle.Composure or PowerStyle.Perfect or PowerStyle.BlueZenith =>
                    owner.Player is { } player ? Wallet(player) : null,
                _ => null
            }
        };
        if (at == Vector2.Zero && control is not null && control.IsInsideTree())
            at = Center(control);
        display._stage.Call("pulse", (int)style, (int)beat, at, value);
        if (beat == PowerBeat.Rescue && !owner.IsDead)
            display._body.Call("recover_power_card", (int)style);
        display.UpdateMarks();
    }

    internal static void PerfectReward(Player player)
    {
        if (Wallet(player) is { } anchor)
            Reward(anchor, PowerStyle.Perfect, 0);
    }

    internal static void ShowModChoices(Creature owner, int count) =>
        Existing(owner)?._body.Call("show_mod_choices", count);

    internal static void CostRework(CardModel card)
    {
        if (TestMode.IsOn || NPlayerHand.Instance?.GetCard(card) is not { } view || !view.IsInsideTree())
            return;
        var anchor = view.GetNodeOrNull<Control>("%EnergyLabel");
        var origin = anchor is null ? CanvasPoint(view, view.Size * new Vector2(0.10f, 0.12f)) : Center(anchor);
        if (MakeLayer(view) is { } stage)
            stage.Call("single_pulse", (int)PowerStyle.PpRework, (int)PowerBeat.Trigger, origin, 0.54f);
    }

    [HarmonyPatch(typeof(NCard), "UpdateEnergyCostVisuals")]
    private static class FixedCostBadge
    {
        private static void Postfix(NCard __instance, PileType pileType)
        {
            const string name = "PippiCostClip";
            var badge = __instance.GetNodeOrNull<Node2D>(name);
            if (pileType != PileType.Hand || __instance.Model is not { IsMutable: true } model ||
                model.Owner is not { Character: Pippi } player ||
                player.Creature.GetPower<PpReworkPower>()?.IsFixedCost(model) != true)
            {
                badge?.Hide();
                return;
            }

            if (badge is null && MakeLayer(__instance) is { } layer)
            {
                badge = layer;
                badge.Name = name;
                var point = __instance.GetNodeOrNull<Control>("%EnergyLabel");
                var center = point is null ? __instance.Size * new Vector2(0.10f, 0.12f) :
                    __instance.GetGlobalTransformWithCanvas().AffineInverse() * Center(point);
                badge.Position = center + new Vector2(-13, -15);
                badge.Call("badge", (int)PowerStyle.PpRework);
            }
            badge?.Show();
        }
    }

    internal static void Reward(Control anchor, PowerStyle style, int slot)
    {
        if (MakeLayer(anchor) is { } stage)
            stage.Call("single_pulse", (int)style, (int)PowerBeat.Reward,
                CanvasPoint(anchor, new Vector2(anchor.Size.X + 22 + 29 * slot, anchor.Size.Y * 0.5f)), 0.58f);
    }

    private void Mark(PowerStyle kind, int count, CanvasItem? anchor = null, int state = 0)
    {
        if (anchor is { } node && GodotObject.IsInstanceValid(node) && node.IsInsideTree())
            _stage.Call("mark", (int)kind, count, node, state);
        else
            _stage.Call("mark", (int)kind, count, default(Variant), state);
    }

    private void UpdateMarks()
    {
        if (_owner.Player is not { } player || _owner.CombatState is not { } combat)
            return;
        var fight = PippiFight.For(_owner);
        var room = LocalContext.IsMe(player) ? NCombatRoom.Instance : null;
        var bpm = Icon(_owner.GetPower<BpmPower>());
        var combo = Icon(_owner.GetPower<ComboPower>());
        var wallet = Wallet(player);
        bool light = LightMode.For(player);
        foreach (var style in _applied)
        {
            switch (style)
            {
                case PowerStyle.BurningHeart:
                    Mark(style, _owner.HasPower<BurningHeartPower>() ? (light ? 1 : 2) -
                        CommonCardBudget.TurnUses(_owner, "BurningHeart") : -1);
                    break;
                case PowerStyle.Burst:
                    var burst = _owner.GetPower<BurstHitPower>();
                    Mark(style, burst?.VisualRemaining ?? -1, combo, burst?.Amount ?? 0);
                    break;
                case PowerStyle.BpFifty:
                    var bpFifty = _owner.GetPower<BpFiftyPower>();
                    Mark(style, bpFifty is not null ? fight?.BpFiftyPp ?? 0 : -1, wallet, bpFifty?.VisualCanAward == true ? 1 : 0);
                    break;
                case PowerStyle.SlashAlt:
                    Mark(style, _owner.HasPower<SlashAltPower>() ? 1 - CommonCardBudget.TurnUses(_owner, "SlashAlt") : -1, bpm);
                    break;
                case PowerStyle.RestSlider:
                    int ordinary = _owner.GetPowerAmount<BufferPower>() - BeatmapBuffer.Count(_owner.GetPower<BufferPower>());
                    _restSliderLayers = Math.Clamp(_restSliderLayers, 0, Math.Max(0, ordinary));
                    Mark(style, _restSliderLayers > 0 ? _restSliderLayers : -1);
                    break;
                case PowerStyle.KeySequence:
                    var sequence = _owner.GetPower<KeySequencePower>();
                    Mark(style, sequence?.VisualProgress ?? -1, state: sequence?.VisualAvailable == true ? 1 : 0);
                    break;
                case PowerStyle.BackhandFlick:
                    Mark(style, _owner.GetPower<BackhandFlickPower>()?.VisualRemaining ?? -1, room?.Ui?.DiscardPile);
                    break;
                case PowerStyle.Supporter:
                    Mark(style, fight?.HasPpMultiplier == true ? 1 : -1, wallet);
                    break;
                case PowerStyle.ComboBreak:
                    Mark(style, _owner.HasPower<ComboBreakPower>() ? 1 : -1);
                    break;
                case PowerStyle.AiNoSukima:
                    var ai = _owner.GetPower<AiNoSukimaPower>();
                    Mark(style, ai?.VisualRemaining ?? -1, bpm, ai?.Amount ?? 0);
                    break;
                case PowerStyle.Autopilot:
                    var enemy = _owner.HasPower<AutopilotModPower>() ? AutopilotModPower.LowestEnemy(_owner) : null;
                    Mark(style, _owner.HasPower<AutopilotModPower>() ? 1 : -1);
                    if (_aim != enemy)
                    {
                        _aim = enemy;
                        _stage.Call("aim", enemy?.GetCreatureNode()?.Body is Node2D target ? target : default(Variant));
                    }
                    break;
                case PowerStyle.Composure:
                    Mark(style, fight is { ComposurePp: > 0 } ? 1 : -1, wallet);
                    break;
                case PowerStyle.Easy:
                    int ez = _owner.GetPowerAmount<EasyModPower>();
                    Mark(style, ez > 0 ? ez : -1);
                    break;
                case PowerStyle.HalfTime:
                    var halfTime = _owner.GetPower<HalfTimeModPower>();
                    Mark(style, halfTime?.DisplayAmount ?? -1, state: light ? halfTime?.Amount ?? 0 : 0);
                    break;
                case PowerStyle.Hidden:
                    UpdateHiddenMark();
                    break;
                case PowerStyle.ModForm:
                    Mark(style, _owner.HasPower<ModFormPower>() ? 1 : -1, room?.Ui?.Hand, light ? 2 : 3);
                    break;
                case PowerStyle.Nightcore:
                    Mark(style, _owner.GetPower<NightcoreModPower>()?.VisualProgress ?? -1);
                    break;
                case PowerStyle.NumberOne:
                    Mark(style, _owner.HasPower<NumberOnePower>() ? 1 : -1, combo);
                    break;
                case PowerStyle.Perfect:
                    Mark(style, fight?.CanStillPerfect(player, combat.RoundNumber) == true ? 1 : -1, wallet);
                    break;
                case PowerStyle.PpRework:
                    var rework = _owner.GetPower<PpReworkPower>();
                    Mark(style, rework is not null ? 1 : -1, room?.Ui?.Hand, rework?.VisualReady == true ? 1 : 0);
                    break;
                case PowerStyle.SeeYouNextTime:
                    Mark(style, _owner.GetPower<SeeYouNextTimePower>()?.VisualRemaining ?? -1);
                    break;
                case PowerStyle.SpunOut:
                    Mark(style, _owner.HasPower<SpunOutModPower>() ? 1 : -1);
                    break;
                case PowerStyle.SuddenDeath:
                    var suddenDeath = _owner.GetPower<SuddenDeathModPower>();
                    int echoes = suddenDeath?.Amount ?? 0;
                    Mark(style, echoes > 0 ? echoes : -1, null, suddenDeath?.VisualReady == true ? 1 : 0);
                    break;
                case PowerStyle.FreedomDive:
                    Mark(style, _owner.HasPower<FreedomDivePower>() ? FreedomDivePower.Floor : -1, bpm,
                        _owner.GetPowerAmount<BpmPower>() == FreedomDivePower.Floor ? 1 : 0);
                    break;
                case PowerStyle.BlueZenith:
                    int contracts = PpWallet.BlueZenithCount(player);
                    Mark(style, contracts > 0 ? contracts : -1, wallet);
                    break;
                case PowerStyle.GalaxyCollapse:
                    Mark(style, _owner.HasPower<GalaxyCollapsePower>() ? _owner.GetPowerAmount<GalaxyCollapsePower>() : -1, room?.Ui?.Hand);
                    break;
                case PowerStyle.Harumachi:
                    int clover = _owner.Powers.OfType<HarumachiCloverPower>().Select(p => p.Amount).DefaultIfEmpty().Min();
                    Mark(style, clover > 0 ? clover : -1);
                    break;
            }
        }
    }

    private sealed class Acquisition(CardPlay play, PowerStyle style, PippiPowerDisplay display)
    {
        internal PowerStyle Style => style;
        internal Creature Owner => play.Player.Creature;
        internal CardModel Card => play.Card;
        internal readonly Acquisition? Parent = Current.Value;
        private bool _lit;
        private readonly int _bpmOnPlay = play.Player.Creature.GetPowerAmount<BpmPower>();

        internal void Light()
        {
            if (_lit || Existing(Owner) != display || Owner.IsDead)
                return;
            _lit = true;
            display._applied.Add(style);
            display._body.Call("begin_power_card", (int)style);
            display._stage.Call("acquire", (int)style);
            display.UpdateMarks();
        }

        internal void Finish()
        {
            // Several Powers also complete without a separate positive PowerCmd at cap.
            if (!_lit && style is not (PowerStyle.BlueZenith or PowerStyle.Perfect))
                Light();
            if (style == PowerStyle.Vibro)
            {
                int gained = Owner.GetPowerAmount<BpmPower>() - _bpmOnPlay;
                if (gained > 0)
                {
                    display.Mark(style, gained);
                    Signal(Owner, style, value: gained);
                }
            }
            display.UpdateMarks();
        }
    }

    [HarmonyPatch]
    private static class PlayMotion
    {
        private static IEnumerable<MethodBase> TargetMethods()
        {
            yield return AccessTools.DeclaredMethod(typeof(BeatmapCard), "OnPlay");
            foreach (var type in Styles.Keys.Where(type => !typeof(BeatmapCard).IsAssignableFrom(type)))
                yield return AccessTools.DeclaredMethod(type, "OnPlay");
        }

        private static void Prefix(CardPlay __1, out Acquisition? __state)
        {
            __state = null;
            if (Supports(__1) && GetOrCreate(__1.Player.Creature) is { } display)
                Current.Value = __state = new Acquisition(__1, Styles[__1.Card.GetType()], display);
        }

        private static void Postfix(Acquisition? __state, ref Task __result)
        {
            if (__state is null)
                return;
            Current.Value = __state.Parent;
            __result = Finish(__result, __state);
        }

        private static async Task Finish(Task task, Acquisition cast)
        {
            await task;
            cast.Finish();
        }

        private static void Finalizer(Exception? __exception, Acquisition? __state)
        {
            if (__exception is not null && Current.Value == __state)
                Current.Value = __state?.Parent;
        }
    }

    [HarmonyPatch(typeof(Hook), nameof(Hook.AfterPowerAmountChanged))]
    private static class PowerAcquired
    {
        private static void Prefix(PowerModel power, decimal amount, CardModel? cardSource)
        {
            if (amount > 0 && power is BufferPower && cardSource is RestSlider && Existing(power.Owner) is { } display)
                display._restSliderLayers += (int)amount;
            if (amount > 0 && Current.Value is { } cast && cast.Card == cardSource && cast.Owner == power.Owner)
                cast.Light();
            if (power is BlueZenithPower && amount > 0 && GetOrCreate(power.Owner) is { } zenith)
                zenith._applied.Add(PowerStyle.BlueZenith);
            Refresh(power.Owner);
        }
    }

    [HarmonyPatch(typeof(Hook), nameof(Hook.AfterBlockGained))]
    private static class ComposureGuard
    {
        private static void Prefix(Creature creature, decimal amount, CardModel? cardSource)
        {
            if (amount <= 0 || Current.Value is not { } cast || cast.Card != cardSource || cast.Owner != creature)
                return;
            if (cast.Style == PowerStyle.Composure)
                Signal(creature, PowerStyle.Composure);
            else if (cast.Style is (PowerStyle.BurningHeart or PowerStyle.SlashAlt) &&
                     Existing(creature) is { } display && display._stage.HasMethod("guard"))
                display._stage.Call("guard", (int)cast.Style);
        }
    }

    [HarmonyPatch(typeof(BufferPower), nameof(BufferPower.AfterModifyingHpLostAfterOsty))]
    private static class BufferConsumed
    {
        private static void Prefix(BufferPower __instance)
        {
            if (BeatmapBuffer.Count(__instance) != 0 || Existing(__instance.Owner) is not { _restSliderLayers: > 0 } display)
                return;
            display._restSliderLayers--;
            Signal(__instance.Owner, PowerStyle.RestSlider, PowerBeat.Spent);
        }
    }

    // Hidden also reacts on the character when Intangible flashes.
    // Leave the game's trigger icon and all other power feedback intact.
    [HarmonyPatch(typeof(NPowerFlashVfx), nameof(NPowerFlashVfx.Create))]
    private static class HiddenTrigger
    {
        private static void Postfix(PowerModel power)
        {
            if (power is IntangiblePower && Existing(power.Owner) is { } display &&
                display._applied.Contains(PowerStyle.Hidden))
                Signal(power.Owner, PowerStyle.Hidden);
        }
    }

    [HarmonyPatch(typeof(NPower), nameof(NPower._Ready))]
    private static class WatchIcon
    {
        private static void Postfix(NPower __instance, PowerModel? ____model)
        {
            // Standalone power icons can enter the tree before a model is assigned.
            if (____model is { } model)
            {
                Icons.Remove(model);
                Icons.Add(model, __instance);
            }
        }
    }

    private void UpdateHiddenMark()
    {
        int intangible = _owner.GetPowerAmount<IntangiblePower>();
        int nemesis = _owner.GetPowerAmount<NemesisPower>();
        Mark(PowerStyle.Hidden, intangible > 0 || nemesis > 0 ? intangible : -1, state: nemesis);
    }

    [HarmonyPatch(typeof(Creature), nameof(Creature.RemovePowerInternal))]
    private static class PowerRemoved
    {
        private static void Postfix(Creature __instance, PowerModel power)
        {
            if (Existing(__instance) is not { } display)
                return;
            if (power is BufferPower && !__instance.HasPower<BufferPower>())
            {
                display._restSliderLayers = 0;
                if (display._applied.Remove(PowerStyle.RestSlider))
                    display.Mark(PowerStyle.RestSlider, -1);
            }
            if (power is IntangiblePower or NemesisPower && !__instance.HasPower<IntangiblePower>() &&
                !__instance.HasPower<NemesisPower>() && display._applied.Remove(PowerStyle.Hidden))
                display.Mark(PowerStyle.Hidden, -1);
            if (power is SuddenDeathModPower)
                display._suddenDeathReplay = null;
            display.UpdateMarks();
        }
    }

    [HarmonyPatch(typeof(Hook), nameof(Hook.AfterSideTurnStart))]
    private static class TurnChanged
    {
        private static void Postfix(ICombatState combatState, ref Task __result)
        {
            if (combatState.Players.Any(player => Existing(player.Creature) is not null || player.Creature.HasPower<BlueZenithPower>()))
                __result = RefreshAfter(__result, combatState);
        }

        private static async Task RefreshAfter(Task task, ICombatState combatState)
        {
            await task;
            foreach (var player in combatState.Players)
            {
                if (player.Creature.HasPower<BlueZenithPower>() && GetOrCreate(player.Creature) is { } display)
                    display._applied.Add(PowerStyle.BlueZenith);
                Refresh(player.Creature);
            }
        }
    }

    [HarmonyPatch(typeof(Hook), nameof(Hook.AfterDamageReceived))]
    private static class DamageResolved
    {
        private static void Postfix(ICombatState? combatState)
        {
            // The damage hook also runs for out-of-combat costs.
            if (combatState is null)
                return;

            foreach (var player in combatState.Players)
                Refresh(player.Creature);
        }
    }
}
