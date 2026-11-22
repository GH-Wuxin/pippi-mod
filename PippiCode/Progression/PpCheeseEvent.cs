using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Models.Events;
using MegaCrit.Sts2.Core.Models.Relics;

namespace Pippi.PippiCode.Progression;

internal static class PpCheeseEvent
{
    internal const string TextKey = "PIPPI_CHEESE_PP";

    internal static void AddOption(PpEventPage page, RoomFullOfCheese room) =>
        page.Reward("SEARCH", 250, async () => { await RelicCmd.Obtain<ChosenCheese>(room.Owner!); });
}
