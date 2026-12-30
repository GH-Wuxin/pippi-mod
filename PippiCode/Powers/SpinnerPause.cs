using System.Runtime.CompilerServices;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.Models;
using Pippi.PippiCode.Character;

namespace Pippi.PippiCode.Powers;

// Keep the real instance on its owner so stacks, cleansing and private counters
// survive a lap. A new application after removal is a new, active instance.
internal static class SpinnerPause
{
    private const int Turns = 3;
    private static readonly ConditionalWeakTable<ICombatState, Dictionary<PowerModel, Pause>> Pauses = new();

    private sealed class Pause(PowerModel power, Dictionary<PowerModel, Pause> pauses)
    {
        internal int Started;
        private TextureRect? _icon;
        private Color _tint;
        private Label? _count;

        internal void End()
        {
            power.Removed -= End;
            pauses.Remove(power);
            ClearIcon();
        }

        private void ClearIcon()
        {
            if (GodotObject.IsInstanceValid(_icon)) _icon!.SelfModulate = _tint;
            if (GodotObject.IsInstanceValid(_count)) _count!.QueueFree();
            _icon = null;
            _count = null;
        }

        internal void Show()
        {
            var node = PippiPowerDisplay.Icon(power);
            if (node?.GetNodeOrNull<TextureRect>("%Icon") is not { } icon) return;
            if (_icon != icon || !GodotObject.IsInstanceValid(_count))
            {
                ClearIcon();
                _icon = icon;
                _tint = icon.SelfModulate;
                icon.SelfModulate = _tint * new Color(.43f, .43f, .43f, .7f);
                // Leave the game's stack count in the lower right.
                _count = new Label
                {
                    Name = "PippiSpinnerPause", Position = new Vector2(-3, -8),
                    MouseFilter = Control.MouseFilterEnum.Ignore, ZIndex = 1
                };
                _count.AddThemeFontSizeOverride("font_size", 19);
                _count.AddThemeColorOverride("font_color", new Color("ffda87"));
                _count.AddThemeColorOverride("font_outline_color", new Color("191729"));
                _count.AddThemeConstantOverride("outline_size", 5);
                node.AddChild(_count);
            }
            _count!.Text = (Turns - Math.Max(0, Started - 1)).ToString();
        }
    }

    internal static void Start(ICombatState combat, PowerModel power)
    {
        var pauses = Pauses.GetOrCreateValue(combat);
        var pause = new Pause(power, pauses);
        if (!pauses.TryAdd(power, pause)) return;
        power.Removed += pause.End;
        pause.Show();
        RefreshCosts(power);
    }

    private static void RefreshCosts(PowerModel power)
    {
        if (power is TagCoOpPower) PartyRelay.Refresh(power.CombatState);
        else if (power.Owner.Player is { } player) PippiFight.RefreshHandCosts(player);
    }

    internal static void RefreshIcon(PowerModel power)
    {
        if (power.IsMutable && power.Owner?.CombatState is { } combat && Pauses.TryGetValue(combat, out var pauses) &&
            pauses.TryGetValue(power, out var pause)) pause.Show();
    }

    internal static bool Active(PowerModel power) => power.Owner?.CombatState is not { } combat ||
        !Pauses.TryGetValue(combat, out var pauses) || !pauses.ContainsKey(power);

    // Some Pippi powers are read by the chart controller instead of listening
    // directly. Independently applied instances can have different timers.
    internal static T? ActivePower<T>(this Creature owner) where T : PowerModel
    {
        var first = owner.GetPower<T>();
        return first == null || Active(first) ? first : owner.GetPowerInstances<T>().FirstOrDefault(Active);
    }

    internal static PowerModel[] Timers(ICombatState combat) =>
        Pauses.TryGetValue(combat, out var pauses) ? pauses.Keys.ToArray() : [];

    [HarmonyPatch(typeof(CombatState), nameof(CombatState.IterateHookListeners))]
    private static class SuppressHooks
    {
        private static void Postfix(CombatState __instance, ref IEnumerable<AbstractModel> __result)
        {
            if (Pauses.TryGetValue(__instance, out var pauses) && pauses.Count > 0)
                __result = __result.Where(model => model is not PowerModel power || !pauses.ContainsKey(power));
        }
    }

    // Resume before the first start-of-turn hook, even when a phase transition
    // has already removed the spinner. Extra turns count for their owner only.
    [HarmonyPatch(typeof(Hook), nameof(Hook.BeforeSideTurnStart))]
    private static class CountStarts
    {
        private static void Prefix(ICombatState combatState, CombatSide side, IReadOnlyList<Creature> participants)
        {
            if (side != CombatSide.Player || !Pauses.TryGetValue(combatState, out var pauses)) return;
            foreach (var (power, pause) in pauses.ToArray())
            {
                if (!participants.Contains(power.Owner)) continue;
                if (++pause.Started <= Turns) pause.Show();
                else
                {
                    pause.End();
                    RefreshCosts(power);
                }
            }
        }
    }
}
