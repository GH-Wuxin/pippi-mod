using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Events;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Rooms;

namespace Pippi.PippiCode.Progression.Events;

internal static class BannedEncounter
{
    private static readonly AccessTools.FieldRef<ActModel, RoomSet> Rooms =
        AccessTools.FieldRefAccess<ActModel, RoomSet>("_rooms");
    internal static bool Matches(Player owner, EncounterModel e, int act) =>
        act == 1 && RoomEventProgress.Get(owner).BanId == e.Id.Entry;

    internal static void Remove(Player player, EncounterModel banned)
    {
        var act = player.RunState.Act;
        var rooms = Rooms(act);
        var elite = banned.RoomType == RoomType.Elite;
        var alternatives = (elite ? act.AllEliteEncounters : act.AllRegularEncounters)
            .Where(e => e.Id != banned.Id).DistinctBy(e => e.Id).OrderBy(e => e.Id.Entry, StringComparer.Ordinal).ToArray();
        if (alternatives.Length == 0) return;
        var encounters = elite ? rooms.eliteEncounters : rooms.normalEncounters;
        var rng = RoomEventBattle.SharedRng(player, "ban/replace");
        for (int i = 0; i < encounters.Count; ++i)
            if (encounters[i].Id == banned.Id)
                encounters[i] = alternatives[rng.NextInt(alternatives.Length)];
        var save = RoomEventProgress.Get(player);
        save.BanId = banned.Id.Entry;
        RoomEventProgress.Store(player);
    }
}
