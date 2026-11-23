using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using MegaCrit.Sts2.Core.Runs;
using PippiCharacter = Pippi.PippiCode.Character.Pippi;

namespace Pippi.PippiCode.Character;

[HarmonyPatch(typeof(NCombatUi), nameof(NCombatUi.Activate))]
internal static class PippiReorganizeUi
{
    private const string ButtonName = "PippiReorganizeButton";

    private static void Postfix(NCombatUi __instance, CombatState state)
    {
        var player = LocalContext.GetMe(state);
        if (player?.Character is not PippiCharacter || player.PlayerCombatState is not { } combat)
            return;
        if (__instance.GetNodeOrNull<NPopupYesNoButton>(ButtonName) is { } old)
        {
            __instance.RemoveChild(old);
            old.QueueFree();
        }

        var button = GD.Load<PackedScene>("res://scenes/ui/abandon_run_no_button.tscn")
            .Instantiate<NPopupYesNoButton>();
        button.Name = ButtonName;
        button.FocusMode = Control.FocusModeEnum.All;
        __instance.AddChild(button);
        button.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.BottomRight);
        button.Position = new Vector2(__instance.Size.X - 350, __instance.Size.Y - 295);
        button.TooltipText = PippiReorganize.Text("tooltip").GetFormattedText();
        button.DisconnectHotkeys();
        if (button.GetNodeOrNull<Control>("HotkeyIcon") is { } hotkey)
        {
            hotkey.Modulate = Colors.Transparent;
            hotkey.MouseFilter = Control.MouseFilterEnum.Ignore;
        }

        bool queued = false;
        void Refresh()
        {
            if (!GodotObject.IsInstanceValid(button))
                return;
            var data = PippiBalance.For(player);
            button.SetText(PippiReorganize.Text(data?.ReorganizeUsed == true ? "used" :
                data?.ReorganizePending == true || queued ? "pending" : "button").GetFormattedText());
            button.SetEnabled(!queued && PippiReorganize.CanUse(player));
            button.DisconnectHotkeys();
        }

        void Changed(Player who)
        {
            if (who != player)
                return;
            queued = false;
            Refresh();
        }

        void PhaseChanged()
        {
            if (combat.Phase != PlayerTurnPhase.Play)
                queued = false;
            Refresh();
        }

        void InputChanged(CombatState _) => Refresh();

        button.Released += _ =>
        {
            if (queued || !PippiReorganize.CanUse(player))
                return;
            queued = true;
            Refresh();
            try
            {
                RunManager.Instance.ActionQueueSynchronizer.RequestEnqueue(
                    new PippiReorganizeAction(player, combat.TurnNumber));
            }
            catch
            {
                queued = false;
                Refresh();
                throw;
            }
        };

        PippiReorganize.Changed += Changed;
        combat.PlayerTurnPhaseChanged += PhaseChanged;
        combat.Hand.ContentsChanged += Refresh;
        CombatManager.Instance.PlayerActionsDisabledChanged += InputChanged;
        button.TreeExiting += () =>
        {
            PippiReorganize.Changed -= Changed;
            combat.PlayerTurnPhaseChanged -= PhaseChanged;
            combat.Hand.ContentsChanged -= Refresh;
            CombatManager.Instance.PlayerActionsDisabledChanged -= InputChanged;
        };

        // A keyboard/controller player can reach the ability from the end-turn button.
        button.FocusNeighborBottom = button.GetPathTo(__instance.EndTurnButton);
        __instance.EndTurnButton.FocusNeighborTop = __instance.EndTurnButton.GetPathTo(button);
        Refresh();
    }
}
