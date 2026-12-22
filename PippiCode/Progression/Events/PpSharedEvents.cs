using System.Runtime.CompilerServices;
using Godot;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Events;
using MegaCrit.Sts2.Core.GameActions;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Cards;
using MegaCrit.Sts2.Core.Multiplayer.Game;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using MegaCrit.Sts2.Core.Nodes.Multiplayer;
using MegaCrit.Sts2.Core.Platform;
using MegaCrit.Sts2.Core.Runs;
using PippiCharacter = Pippi.PippiCode.Character.Pippi;

namespace Pippi.PippiCode.Progression;

internal static class PpSharedEvents
{
    private static readonly ConditionalWeakTable<EventOption, object> Wrapped = new();

    internal static void OfferPersonalPayment(PpEventPage.Offer offer)
    {
        if (offer.Original is not { } origin || offer.Button.IsLocked ||
            !Wrapped.TryAdd(origin, new object()) || PpEventPage.Callback.GetValue(origin) is not Func<Task> native) return;
        PpEventPage.Callback.SetValue(origin, (Func<Task>)(async () =>
        {
            if (await Confirm(offer.Owner, offer.Button.Title, offer.Button.Description, "CONFIRM", "ORDINARY") && await offer.Pay()) return;
            await native();
        }));
    }

    internal static Task<bool> Confirm(Player player, LocString title, LocString body, string yes, string no) =>
        Confirm(player, title, body, PpEventPage.Common(yes), PpEventPage.Common(no));

    internal static async Task<bool> Confirm(Player player, LocString title, LocString body, LocString yes, LocString no)
    {
        var manager = RunManager.Instance;
        var sync = manager.PlayerChoiceSynchronizer;
        uint choice = sync.ReserveChoiceId(player);
        if (!LocalContext.IsMe(player) || manager.NetService.Type == NetGameType.Replay)
            return (await sync.WaitForRemoteChoice(player, choice)).AsIndex() == 1;
        bool accepted = await AskLocally(title, body, yes, no);
        sync.SyncLocalChoice(player, choice, PlayerChoiceResult.FromIndex(accepted ? 1 : 0));
        return accepted;
    }

    internal static async Task<bool> AskLocally(LocString title, LocString body, LocString yes, LocString no)
    {
        if (NModalContainer.Instance is not { OpenModal: null } container || NGenericPopup.Create() is not { } popup)
            return false;
        container.Add(popup);
        var closed = new TaskCompletionSource<bool>();
        popup.TreeExiting += () => closed.TrySetResult(false);
        try
        {
            var result = popup.WaitForConfirmation(body, title, no, yes);
            return await await Task.WhenAny(result, closed.Task);
        }
        finally
        {
            // QueueFree on the popup alone leaves the modal backstop consuming input.
            if (GodotObject.IsInstanceValid(container) && ReferenceEquals(container.OpenModal, popup)) container.Clear();
        }
    }

    // The base game resolves a shared vote by drawing one ballot. The purchase additionally
    // needs explicit consent from every player, including the one whose wallet is charged.
    private sealed class Ballot
    {
        public required Task<bool> Result;
        public int Pending;
    }
    private static readonly ConditionalWeakTable<EventModel, Ballot> Ballots = new();

    internal static async Task<bool> VoteForKey(Player sponsor, LocString title, LocString body)
    {
        var sharedRoom = RunManager.Instance.EventSynchronizer.Events.FirstOrDefault();
        if (sharedRoom is null) return false;
        var players = sponsor.RunState.Players;
        var ballot = Ballots.GetValue(sharedRoom, _ => new Ballot { Pending = players.Count, Result = Vote() });
        try { return await ballot.Result; }
        finally { if (--ballot.Pending == 0) Ballots.Remove(sharedRoom); }

        async Task<bool> Vote()
        {
            var votes = await Task.WhenAll(players.Select(p => Confirm(p, title, body, "KEY_YES", "KEY_NO")));
            return votes.All(v => v) && PpWallet.TrySpend(sponsor, PpWallet.EventPrice(sponsor, 220));
        }
    }
}

internal sealed partial class PpEventPage
{
    private void OfferSecondUnlock()
    {
        // In a party any member's quest key opens this event for everyone; two solo keys already buy both rewards.
        int keys = Owner.Deck.Cards.Count(c => c is LanternKey);
        if (InParty ? !Owner.RunState.Players.Any(p => p.Deck.Cards.Any(c => c is LanternKey)) : keys != 1) return;
        foreach (var original in originals)
        {
            bool cage = original.TextKey.EndsWith(".options.UNLOCK_CAGE", StringComparison.Ordinal);
            if (!cage && !original.TextKey.EndsWith(".options.UNLOCK_CHEST", StringComparison.Ordinal)) continue;
            Callback.SetValue(original, (Func<Task>)(async () =>
            {
                await NativeMethod(room, "RemoveLanternKeysForInitialChoice")();
                await NativeMethod(room, cage ? "UnlockCage" : "UnlockChest")();
                string key = cage ? "CHEST" : "CAGE";
                var firstResult = new LocString("events", room.Id.Entry + ".pages." + (cage ? "UNLOCK_CAGE" : "UNLOCK_CHEST") + ".description");
                Func<Task> other = NativeMethod(room, cage ? "UnlockChest" : "UnlockCage");
                if (InParty)
                {
                    int price = PpWallet.EventPrice(Owner, 600);
                    if (PpWallet.Balance(Owner) >= price &&
                        await PpSharedEvents.Confirm(Owner, Text(room, key, "title", price), Text(room, key, "description", price), "CONFIRM", "DONE") &&
                        PpWallet.TrySpend(Owner, price))
                    {
                        await other();
                        Finish(room, Text(room, key, "result", price));
                    }
                    else Finish(room, firstResult);
                    return;
                }
                void ShowSecond()
                {
                    var next = new PpEventPage(room, firstResult, []) { reopen = ShowSecond };
                    next.Reward(key, 600, other);
                    var leave = new EventOption(room, () => { Finish(room, firstResult); return Task.CompletedTask; },
                        Common("DONE"), new LocString("events", "PROCEED.description"), "PIPPI_PP.DONE", []).ThatWontSaveToChoiceHistory();
                    next.Navigate(firstResult, [next.offers[0].Button, leave]);
                }
                ShowSecond();
            }));
        }
    }

    private async Task GiveKey()
    {
        var card = Owner.RunState.CreateCard<LanternKey>(Owner);
        CardCmd.PreviewCardPileAdd(await CardPileCmd.Add(card, PileType.Deck), 1.2f, CardPreviewStyle.EventLayout);
    }

    private void AddLanternChoice()
    {
        if (!InParty) { Reward("BUY", 220, GiveKey); return; }
        foreach (var sponsor in Owner.RunState.Players.Where(p => p.Character is PippiCharacter && p.Creature.IsAlive))
        {
            int price = PpWallet.EventPrice(sponsor, 220);
            var name = PlatformUtil.GetPlayerName(RunManager.Instance.NetService.Platform, sponsor.NetId);
            var title = Text(room, "BUY", "title", price);
            var body = Common("KEY_VOTE");
            body.Add("PpName", name);
            body.Add("PpCost", price);
            async Task Buy()
            {
                if (await PpSharedEvents.VoteForKey(sponsor, title, body))
                {
                    await GiveKey();
                    Finish(room, Text(room, "BUY", "result", price));
                }
                else
                {
                    var regenerate = HarmonyLib.AccessTools.Method(room.GetType(), "GenerateInitialOptions")
                        .CreateDelegate<Func<IReadOnlyList<EventOption>>>(room);
                    Show(room, room.InitialDescription, regenerate());
                }
            }
            var option = new EventOption(room, PpWallet.Balance(sponsor) >= price ? Buy : null, title, body, Prefix(room, "BUY"), []);
            offers.Add(new(Owner, option, null, async () => { await Buy(); return true; }));
        }
    }
}
