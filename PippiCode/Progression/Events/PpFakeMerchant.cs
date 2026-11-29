using System.Runtime.CompilerServices;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Events;
using MegaCrit.Sts2.Core.Models.Potions;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using MegaCrit.Sts2.Core.Nodes.Events.Custom;
using MegaCrit.Sts2.Core.Nodes.Multiplayer;
using PippiCharacter = Pippi.PippiCode.Character.Pippi;

namespace Pippi.PippiCode.Progression;

internal static class PpFakeMerchant
{
    private static readonly ConditionalWeakTable<NFakeMerchant, object> Challenged = new();

    [HarmonyPatch(typeof(NFakeMerchant), nameof(NFakeMerchant._Ready))]
    private static class ShowChallenge
    {
        private static void Postfix(NFakeMerchant __instance, FakeMerchant ____event)
        {
            var room = ____event;
            if (room.StartedFight || room.Owner is not { Character: PippiCharacter } player) return;
            int price = PpWallet.EventPrice(player, 180);
            var button = GD.Load<PackedScene>("res://scenes/ui/abandon_run_no_button.tscn").Instantiate<NPopupYesNoButton>();
            button.Name = "PippiExposeMerchant";
            __instance.AddChild(button);
            button.AnchorLeft = button.AnchorRight = 1;
            button.AnchorTop = button.AnchorBottom = 1;
            button.OffsetLeft = -325; button.OffsetRight = -55;
            button.OffsetTop = -235; button.OffsetBottom = -165;
            button.FocusMode = Control.FocusModeEnum.All;
            button.DisconnectHotkeys();
            if (button.GetNodeOrNull<Control>("%HotkeyIcon") is { } icon) icon.Hide();
            var title = PpEventPage.Text(room, "EXPOSE", "title", price);
            var tip = PpEventPage.Text(room, "EXPOSE", "description", price);
            button.SetText($"{title.GetFormattedText()}  ·  {price} pp");
            button.TooltipText = tip.GetFormattedText();
            bool pending = false;
            void Update()
            {
                button.Visible = !room.StartedFight && !__instance.Inventory.IsOpen && !pending;
                if (PpWallet.Balance(player) >= price && !pending) button.Enable(); else button.Disable();
            }
            void FundsChanged(MegaCrit.Sts2.Core.Entities.Players.Player buyer) { if (buyer == player) Update(); }
            PpWallet.Changed += FundsChanged;
            __instance.Inventory.VisibilityChanged += Update;
            button.TreeExiting += () => { PpWallet.Changed -= FundsChanged; __instance.Inventory.VisibilityChanged -= Update; };
            button.Released += _ => TaskHelper.RunSafely(Challenge());
            Update();
            async Task Challenge()
            {
                if (pending || room.StartedFight || __instance.Inventory.IsOpen || PpWallet.Balance(player) < price) return;
                pending = true;
                Update();
                try
                {
                    if (!await PpSharedEvents.Confirm(player, title, tip, "CONFIRM", "KEY_NO") ||
                        !GodotObject.IsInstanceValid(__instance) || !__instance.IsInsideTree() || !PpWallet.TrySpend(player, price)) return;
                    __instance.BlockInput();
                    try
                    {
                        // Open the narrative after the previous popup's release and tree-exit callbacks have finished.
                        await __instance.ToSignal(__instance.GetTree(), SceneTree.SignalName.ProcessFrame);
                        if (!GodotObject.IsInstanceValid(__instance) || !__instance.IsInsideTree() ||
                            !await PpSharedEvents.AskLocally(room.Title, PpEventPage.Text(room, "EXPOSE", "result", price), PpEventPage.Common("CONFIRM")))
                        {
                            PpWallet.Refund(player, price);
                            return;
                        }
                        __instance.MerchantButton.Disable();
                        Challenged.Add(__instance, new object());
                        // The original event builds the combat reward from the remaining stock; this token is never put in a potion slot.
                        var token = (FoulPotion)ModelDb.Potion<FoulPotion>().ToMutable();
                        await room.FoulPotionThrown(token);
                    }
                    catch
                    {
                        if (!room.StartedFight) PpWallet.Refund(player, price);
                        throw;
                    }
                    finally
                    {
                        Challenged.Remove(__instance);
                        if (GodotObject.IsInstanceValid(__instance) && __instance.IsInsideTree()) __instance.UnblockInput();
                    }
                }
                finally
                {
                    pending = false;
                    if (GodotObject.IsInstanceValid(button) && button.IsInsideTree()) Update();
                }
            }
        }
    }

    [HarmonyPatch(typeof(NFakeMerchant), nameof(NFakeMerchant.FoulPotionThrown))]
    private static class ExposeLine
    {
        private static bool Prefix(NFakeMerchant __instance, ref Task __result)
        {
            if (!Challenged.TryGetValue(__instance, out _)) return true;
            __result = Task.CompletedTask;
            return false;
        }
    }
}
