namespace Pippi.PippiCode.Character;

internal static class PippiBalanceRules
{
    internal const int Reserve = 150;
    internal const int BpmPerEnergy = 50;
    internal const int ComboPerDraw = 100;

    // A card's own printed BPM payment is still due after it is played.
    internal static int AvailableEnergy(int bpm, int floor = 0, int printed = 0) =>
        Math.Max(0, bpm - Math.Max(Reserve, floor + printed)) / BpmPerEnergy;

    internal static int ComboDraws(int gained, ref int remainder)
    {
        int total = remainder + Math.Max(0, gained);
        remainder = total % ComboPerDraw;
        return total / ComboPerDraw;
    }

    internal static int GrowthTier(int peakBpm) => Math.Clamp((peakBpm - 150) / 30, 0, 10);
    internal static int Growth(int completedActs, int peakBpm) => 0;
}
