using HarmonyLib;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Cards;
using MegaCrit.Sts2.Core.Nodes.Cards.Holders;
using MegaCrit.Sts2.Core.Runs;

namespace Pippi.PippiCode.Character;

// With a holder for every card there is no off-screen row to recycle. A moving
// selection screen can look far outside the viewport for one frame. Recycling
// then detaches visible cards, and ReallocateAbove assumes there is a second
// row even for one-row choices. Keep scrolling, but leave these holders bound.
[HarmonyPatch(typeof(NCardGrid), "AllocateCardHolders")]
internal static class CompleteCardGrid
{
    private static bool Prefix(List<List<NGridCardHolder>> ____cardRows, List<CardModel> ____cards, int ____slidingWindowCardIndex)
    {
        if (____slidingWindowCardIndex != 0 || ____cardRows.Count == 0)
            return true;
        int count = 0;
        foreach (var row in ____cardRows) count += row.Count;
        return count != ____cards.Count ||
            RunManager.Instance?.DebugOnlyGetState()?.Players.Any(p => p.Character is Pippi) != true;
    }
}

// Scrolling back in a long selection can recycle the short last row above a
// full one. Native navigation assumes that the upper row has every column.
[HarmonyPatch(typeof(NCardGrid), "UpdateGridNavigation")]
internal static class CardGridNavigation
{
    private static bool Prefix(List<List<NGridCardHolder>> ____cardRows)
    {
        for (int i = 1; i < ____cardRows.Count; i++)
        {
            if (____cardRows[i - 1].Count >= ____cardRows[i].Count) continue;
            if (RunManager.Instance.DebugOnlyGetState()?.Players.Any(p => p.Character is Pippi) != true) return true;
            var rows = ____cardRows.Select(row => row.Where(c => c.Visible).ToArray()).Where(row => row.Length > 0).ToArray();
            for (int r = 0; r < rows.Length; r++)
            {
                var row = rows[r];
                for (int col = 0; col < row.Length; col++)
                {
                    var card = row[col];
                    card.FocusNeighborLeft = row[(col + row.Length - 1) % row.Length].GetPath();
                    card.FocusNeighborRight = row[(col + 1) % row.Length].GetPath();
                    var above = rows[Math.Max(0, r - 1)];
                    var below = rows[Math.Min(rows.Length - 1, r + 1)];
                    card.FocusNeighborTop = above[Math.Min(col, above.Length - 1)].GetPath();
                    card.FocusNeighborBottom = below[Math.Min(col, below.Length - 1)].GetPath();
                }
            }
            return false;
        }
        return true;
    }
}
