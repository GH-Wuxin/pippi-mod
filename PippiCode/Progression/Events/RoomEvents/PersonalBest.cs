using BaseLib.Utils;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Events;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;

namespace Pippi.PippiCode.Progression.Events;

internal sealed record PersonalBest(int Serial, int Act, string Encounter, string Grade, int Pp, int Turns, int Loss)
{
    private static readonly SavedSpireField<CardModel, int> PlayedIn =
        new(() => 0, "PippiBestPerformance");

    public string[]? MonsterIds { get; init; }
    internal static void Initialize() => _ = PlayedIn.Name;

    internal static void Record(Player player, CombatRoom room, PpResult result, int loss)
    {
        int pp = PpWallet.EarnedAmount(player, result.Points);
        var save = RoomEventProgress.Get(player);
        if (pp <= (save.Best?.Pp ?? 0)) return;
        int serial = (save.Best?.Serial ?? 0) + 1;
        save.Best = new PersonalBest(serial, player.RunState.CurrentActIndex + 1,
            room.Encounter.Id.Entry, result.Grade, pp, room.CombatState.RoundNumber, loss)
        {
            MonsterIds = room.Encounter.MonstersWithSlots.Select(slot => slot.Item1.Id.Entry).Distinct().ToArray()
        };
        foreach (var card in RoomEventProgress.ForCombat(room.CombatState).State(player).Played)
            if (player.Deck.Cards.Contains(card)) PlayedIn[card] = serial;
        RoomEventProgress.Store(player);
    }

    internal bool Includes(CardModel card) => PlayedIn[card] == Serial;
    internal string Enemy
    {
        get
        {
            var title = new LocString("encounters", Encounter + ".title");
            if (title.Exists()) return title.GetFormattedText();
            var names = (MonsterIds ?? []).Select(id => new LocString("monsters", id + ".title"))
                .Where(name => name.Exists()).Select(name => name.GetFormattedText()).ToArray();
            return names.Length > 0 ? string.Join(" / ", names) : Encounter.Replace('_', ' ');
        }
    }
}

public sealed partial class KeepHighScore
{
    private PersonalBest? Record => RoomEventProgress.Get(Player).Best;
    public override LocString InitialDescription => Light && Owner != null && Record is { } best
        ? Text("RESULT", ("Act", best.Act), ("Enemy", best.Enemy), ("Grade", best.Grade), ("Pp", best.Pp),
            ("Turns", best.Turns), ("Hp", best.Loss)) : base.InitialDescription;

    private IReadOnlyList<EventOption> BestOptions()
    {
        if (Record is not { } best) return [Leave()];
        return [
            Choice("CASH", () =>
            {
                PpWallet.Refund(Player, best.Pp);
                Finish("CASH");
                return Task.CompletedTask;
            }, Text("CASH", ("Pp", best.Pp))),
            Choice("REPLAY", Player.Deck.Cards.Any(best.Includes) ? () => Edit(false) : null),
            Choice("DELETE", Player.Deck.Cards.Any(c => c.IsRemovable && best.Includes(c)) ? () => Edit(true) : null)
        ];
    }

    private async Task Edit(bool remove)
    {
        if (Record == null || Player.RunState is not RunState run) return;
        var picked = (await CardSelectCmd.FromDeckGeneric(Player, Select(Text("PICK"), 0, 1),
            c => Record.Includes(c) && (!remove || c.IsRemovable))).FirstOrDefault();
        if (picked == null) { Show("INTRO", BestOptions()); return; }
        if (remove)
            await CardPileCmd.RemoveFromDeck([picked]);
        else
        {
            var copy = run.LoadCard(picked.ToSerializable(), Player);
            if (copy.IsUpgradable) CardCmd.Upgrade(copy);
            await DeckPreview.Add([copy]);
        }
        Finish(remove ? "DELETE" : "REPLAY");
    }
}
