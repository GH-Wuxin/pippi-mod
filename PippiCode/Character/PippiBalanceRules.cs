namespace Pippi.PippiCode.Character;

/// <summary>Pure rules shared by combat code and the executable regression tests.</summary>
internal static class PippiBalanceRules
{
    internal static decimal ComboMultiplier(int combo) => 1m + Math.Min(100, Math.Max(0, combo) / 10) / 100m;

    internal static int ComboAfterInjury(int combo, int highestCombo, bool lazer)
    {
        combo = Math.Max(0, combo);
        int loss = Math.Min(120, (int)decimal.Ceiling(combo * 0.2m));
        if (lazer)
            loss = Math.Min(loss, 20);
        int floor = Math.Clamp(highestCombo, 0, 1000) / 2;
        return combo >= floor ? Math.Max(floor, combo - loss) : Math.Max(0, combo - loss);
    }

    internal static int GrowthTier(int peakBpm) => Math.Clamp((peakBpm - 150) / 30, 0, 10);
    internal static int Growth(int completedActs, int peakBpm) => 6 * Math.Clamp(completedActs, 0, 2) + 3 * GrowthTier(peakBpm);

    internal const int BpmDiscountThreshold = 200;
    internal const int BpmFreeThreshold = 300;
    internal const int BpmCost200 = 15;
    internal const int BpmCost300 = 35;

    internal static int BpmPlayCost(int bpm, int reduction, bool waived) => waived ? 0 : Math.Max(0, (bpm switch
    {
        >= BpmFreeThreshold => BpmCost300,
        >= BpmDiscountThreshold => BpmCost200,
        _ => 0
    }) - reduction);
}
