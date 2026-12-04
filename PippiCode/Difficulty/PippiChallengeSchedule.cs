namespace Pippi.PippiCode.Difficulty;

/// <summary>Combat rounds are one-based. Round zero is combat setup, not a turn.</summary>
internal static class PippiChallengeSchedule
{
    internal static bool DoubleTime(int round) => DoubleTime(round, false);
    internal static bool DoubleTime(int round, bool whitecar) => round > 0 && (whitecar ? round % 3 != 1 : round % 3 == 2);
    internal static bool Nightcore(int round) => Nightcore(round, false);
    internal static bool Nightcore(int round, bool whitecar) => round > 0 && (whitecar ? round % 3 != 0 : round % 3 == 1);
    internal static bool Hidden(int round) => HiddenShield(round, thirdForm: false);
    internal static bool HiddenShield(int round, bool thirdForm) => round > 0 && (((round & 1) == 0) == thirdForm);
    internal static int HiddenLayer(int maxHp) => Math.Max(1, (int)((long)maxHp * 8 / 100));
    internal static int HiddenNextLayer(int previous) => previous / 2;
    private static readonly int[] WhitecarShieldPercent = [8, 4, 2];
    internal static int WhitecarShieldLayer(int maxHp, int index) =>
        (uint)index < WhitecarShieldPercent.Length ? Math.Max(1, (int)((long)maxHp * WhitecarShieldPercent[index] / 100)) : 0;

    // Room bands are normal, elite and boss. Encounter health already includes party scaling.
    internal static decimal HealthFactor(int act, int band, bool whitecar = false) => (act, band) switch
    {
        (0, 0) => 2.25m, (0, 1) => 3m,  (0, 2) => 6m,
        (1, 0) => 5m,    (1, 1) => 7m,  (1, 2) => 9m,
        (2, 0) => 8m,    (2, 1) => 10m, (2, 2) => 12m,
        (3, _) => whitecar ? 12m : 1.5m, _ => 1m
    };

    internal static int Strength(int act, int round, bool whitecar = false)
    {
        if (round <= 0) return 0;
        if (whitecar)
            return (act, round) switch
            {
                (0, 2 or 4 or 6) => 2,
                (1, 1) => 1, (1, 4) => 3, (1, 6) => 5,
                (2, _) when round % 2 == 1 => round + 2,
                (3, >= 2) => round + 2,
                _ => 0
            };
        return act == 3 ? (round is 2 or 3 or 4 ? 1 : 0)
            : (round is 1 or 3 or 5 ? act + 1 : 0);
    }

    internal static int BossShield(int maxHp, bool whitecar) =>
        Math.Max(1, (int)((long)maxHp * (whitecar ? 8 : 5) / 100));

    internal static int CrossedLines(int hp, int maxHp, bool whitecar)
    {
        int divisions = whitecar ? 4 : 3, mask = 0;
        for (int i = 1; i < divisions; i++)
            if ((long)hp * divisions <= (long)maxHp * (divisions - i))
                mask |= 1 << (i - 1);
        return mask;
    }

    internal static int HiddenAbsorb(int remaining, decimal damageAfterNativeBlock) =>
        (int)Math.Min(remaining, Math.Floor(Math.Max(0m, damageAfterNativeBlock)));
}
