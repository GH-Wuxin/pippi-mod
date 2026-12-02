using System.Runtime.CompilerServices;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Events;
using MegaCrit.Sts2.Core.Extensions;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Events;
using MegaCrit.Sts2.Core.Models.Potions;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using MegaCrit.Sts2.Core.Nodes.Events.Custom;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Nodes.Vfx;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;
using PippiCharacter = Pippi.PippiCode.Character.Pippi;

namespace Pippi.PippiCode.Progression;

internal static class PpFakeMerchant
{
    private const int BasePrice = 180;
    private const int ExposeOptionIndex = 0;
    private sealed class Visit
    {
        internal FoulPotion? Trigger;
        internal HashSet<FakeMerchant> Prepared { get; } = [];
        internal Action? RefreshButton;
    }

    private static readonly ConditionalWeakTable<FakeMerchant, Visit> Visits = new();
    private static readonly ConditionalWeakTable<NMerchantButton, LocString> ExposeLines = new();
    private static readonly AccessTools.FieldRef<NFakeMerchant, CancellationTokenSource> RoomCancellation =
        AccessTools.FieldRefAccess<NFakeMerchant, CancellationTokenSource>("_cts");

    private static bool CanAfford(IRunState run) => run.Players.All(player =>
        player.Creature.IsAlive && PpWallet.Balance(player) >= PpWallet.EventPrice(player, BasePrice));

    private static Visit? CurrentVisit() =>
        RunManager.Instance.EventSynchronizer.Events.FirstOrDefault() is FakeMerchant first
            ? Visits.GetOrCreateValue(first) : null;

    [HarmonyPatch(typeof(FakeMerchant), nameof(FakeMerchant.IsAllowed))]
    private static class AllowParty
    {
        private static void Postfix(IRunState runState, ref bool __result)
        {
            if (runState.CurrentActIndex >= 1 && runState.Players.Count > 1 &&
                runState.Players.Any(player => player.Character is PippiCharacter) && CanAfford(runState))
                __result = true;
        }
    }

    [HarmonyPatch(typeof(FakeMerchant), "GenerateInitialOptions")]
    private static class AddExposeOption
    {
        private static void Postfix(FakeMerchant __instance, ref IReadOnlyList<EventOption> __result)
        {
            if (__instance.Owner is not { } player || !player.RunState.Players.Any(p => p.Character is PippiCharacter))
                return;

            var option = new EventOption(__instance, () => Expose(__instance), PpEventPage.Prefix(__instance, "EXPOSE"),
                disableOnChosen: false).ThatWontSaveToChoiceHistory();
            option.Description.Add("PpCost", PpWallet.EventPrice(player, BasePrice));
            __result = [option];
        }
    }

    [HarmonyPatch(typeof(NFakeMerchant), nameof(NFakeMerchant._Ready))]
    private static class ShowChallenge
    {
        private static void Postfix(NFakeMerchant __instance, FakeMerchant ____event)
        {
            var room = ____event;
            if (room.StartedFight || room.Owner is not { } player || room.CurrentOptions.Count == 0 ||
                CurrentVisit() is not { } visit)
                return;

            var run = player.RunState;
            var synchronizer = RunManager.Instance.EventSynchronizer;
            int price = PpWallet.EventPrice(player, BasePrice);
            bool inParty = run.Players.Count > 1;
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
            var option = room.CurrentOptions[ExposeOptionIndex];
            var priceText = inParty ? PpEventPage.Text(room, "EXPOSE", "partyPrice", price).GetFormattedText() : $"{price} pp";
            button.SetText($"{option.Title.GetFormattedText()}  ·  {priceText}");

            NMultiplayerVoteContainer? votes = null;
            if (inParty)
            {
                var original = __instance.GetNode<Control>("%ProceedButton")
                    .GetNode<NMultiplayerVoteContainer>("%MultiplayerVoteContainer");
                votes = (NMultiplayerVoteContainer)original.Duplicate();
                votes.Name = "PlayerVotes";
                button.AddChild(votes);
                votes.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.TopWide);
                votes.OffsetTop = -46;
                votes.OffsetBottom = -4;
                votes.MouseFilter = Control.MouseFilterEnum.Ignore;
                votes.Initialize(p => synchronizer.GetPlayerVote(p) == ExposeOptionIndex, run.Players);
            }

            bool CanVote() => visit.Trigger == null && !room.StartedFight && !__instance.Inventory.IsOpen &&
                synchronizer.GetPlayerVote(player) != ExposeOptionIndex && CanAfford(run);

            void Update()
            {
                button.Visible = visit.Trigger == null && !room.StartedFight && !__instance.Inventory.IsOpen;
                votes?.RefreshPlayerVotes();
                if (CanVote())
                    button.Enable();
                else
                    button.Disable();
                button.TooltipText = inParty
                    ? PpEventPage.Text(room, "EXPOSE", CanAfford(run) ? "partyDescription" : "partyLocked", price).GetFormattedText()
                    : option.Description.GetFormattedText();
            }

            void FundsChanged(Player buyer) { if (buyer.RunState == run) Update(); }
            void VoteChanged(Player _) => Update();
            visit.RefreshButton = Update;
            PpWallet.Changed += FundsChanged;
            synchronizer.PlayerVoteChanged += VoteChanged;
            __instance.Inventory.VisibilityChanged += Update;
            button.TreeExiting += () =>
            {
                visit.RefreshButton = null;
                PpWallet.Changed -= FundsChanged;
                synchronizer.PlayerVoteChanged -= VoteChanged;
                __instance.Inventory.VisibilityChanged -= Update;
            };
            button.Released += _ =>
            {
                if (CanVote() && !RunManager.Instance.IsChangingRooms)
                    synchronizer.ChooseLocalOption(ExposeOptionIndex);
            };
            Update();
        }
    }

    private static async Task Expose(FakeMerchant room)
    {
        var manager = RunManager.Instance;
        var synchronizer = manager.EventSynchronizer;
        var visit = Visits.GetOrCreateValue(room);
        if (synchronizer.Events.FirstOrDefault() != room || room.Owner is not { } owner ||
            owner.RunState.CurrentRoom is not EventRoom { CanonicalEvent: FakeMerchant } ||
            visit.Trigger != null || manager.IsChangingRooms)
            return;

        var players = owner.RunState.Players;
        int price = PpWallet.EventPrice(owner, BasePrice);
        if (!CanAfford(owner.RunState))
        {
            visit.RefreshButton?.Invoke();
            return;
        }
        var local = (FakeMerchant)synchronizer.GetLocalEvent();
        var node = local.Node as NFakeMerchant;
        var token = (FoulPotion)ModelDb.Potion<FoulPotion>().ToMutable();
        visit.Trigger = token;
        if (!PpWallet.TrySpendTogether(players, price))
        {
            visit.Trigger = null;
            visit.RefreshButton?.Invoke();
            return;
        }

        var merchant = node?.MerchantButton;
        var proceed = node?.GetNode<Control>("%ProceedButton");
        bool showProceed = proceed?.Visible == true;
        var party = synchronizer.Events.Cast<FakeMerchant>().ToArray();
        try
        {
            if (node != null && merchant != null)
            {
                if (node.Inventory.IsOpen)
                    node.Inventory.Close();
                node.BlockInput();
                merchant.Disable();
                proceed?.Hide();
                var line = PpEventPage.Text(room, "EXPOSE", "dialogue", price);
                ExposeLines.Add(merchant, line);
                await Speak(merchant, line, RoomCancellation(node).Token);
            }

            // The native transition waits for every player's event instance.
            await Task.WhenAll(party.Select(member => member.FoulPotionThrown(token)));
        }
        catch
        {
            if (visit.Prepared.Count == 0)
            {
                visit.Trigger = null;
                foreach (var player in players)
                    PpWallet.Refund(player, price);
            }
            throw;
        }
        finally
        {
            if (merchant != null)
                ExposeLines.Remove(merchant);
            if (GodotObject.IsInstanceValid(node) && node!.IsInsideTree())
            {
                node.UnblockInput();
                if (visit.Trigger == null)
                {
                    if (showProceed)
                        proceed?.Show();
                    if (!node.Inventory.IsOpen)
                        merchant?.Enable();
                    visit.RefreshButton?.Invoke();
                }
            }
        }
    }

    [HarmonyPatch(typeof(FakeMerchant), nameof(FakeMerchant.FoulPotionThrown))]
    private static class ReserveFight
    {
        private static bool Prefix(FakeMerchant __instance, FoulPotion potion, ref Task __result)
        {
            if (CurrentVisit() is not { } visit)
                return true;
            if ((visit.Trigger == null || visit.Trigger == potion) && visit.Prepared.Add(__instance))
            {
                visit.Trigger = potion;
                visit.RefreshButton?.Invoke();
                return true;
            }
            __result = Task.CompletedTask;
            return false;
        }
    }

    [HarmonyPatch(typeof(NFakeMerchant), nameof(NFakeMerchant.FoulPotionThrown))]
    private static class SkipSecondLine
    {
        private static bool Prefix(NFakeMerchant __instance, ref Task __result)
        {
            if (!ExposeLines.TryGetValue(__instance.MerchantButton, out _))
                return true;
            __result = Task.CompletedTask;
            return false;
        }
    }

    private static async Task Speak(NMerchantButton merchant, LocString line, CancellationToken token)
    {
        foreach (var oldBubble in merchant.GetParent().GetChildren().OfType<NSpeechBubbleVfx>())
            oldBubble.QueueFree();
        if (merchant.PlayDialogue(line, duration: 3.0) is { } bubble)
        {
            bubble.GlobalPosition = new Vector2(merchant.GetGlobalRect().GetCenter().X, bubble.GlobalPosition.Y);
            var timer = merchant.GetTree().CreateTimer(bubble.SecondsToDisplay);
            await merchant.ToSignal(timer, SceneTreeTimer.SignalName.Timeout).ToTask().WaitAsync(token);
        }
        token.ThrowIfCancellationRequested();
    }

    [HarmonyPatch(typeof(NMerchantButton), nameof(NMerchantButton.PlayDialogue))]
    private static class KeepExposeLine
    {
        private static bool Prefix(NMerchantButton __instance, LocString? line) =>
            !ExposeLines.TryGetValue(__instance, out var active) || ReferenceEquals(active, line);
    }
}
