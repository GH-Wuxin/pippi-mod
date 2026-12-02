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
    private static readonly int[] WhitecarShieldPercent = [20, 16, 12, 8, 4, 2, 1];
    internal static int WhitecarShieldLayer(int maxHp, int index) =>
        (uint)index < WhitecarShieldPercent.Length ? Math.Max(1, (int)((long)maxHp * WhitecarShieldPercent[index] / 100)) : 0;

    internal static decimal GrowthPerFloor(int act, bool whitecar) => (act, whitecar) switch
    {
        (0, false) => 1.02m, (1, false) => 1.05m, (2, false) => 1.08m,
        (0, true) => 1.03m, (1, true) => 1.07m, (2, true) => 1.10m, _ => 1m
    };

    internal static int WhitecarStrength(int act, int round) => (act, round) switch
    {
        (0, 2 or 4 or 6) => 2,
        (1, 1) => 1, (1, 4) => 3, (1, 6) => 5,
        (2, > 0) when round % 2 == 1 => round + 2, _ => 0
    };

    internal static int HiddenAbsorb(int remaining, decimal damageAfterNativeBlock) =>
        (int)Math.Min(remaining, Math.Floor(Math.Max(0m, damageAfterNativeBlock)));

    internal static int FourthStrength(int round, bool whitecar) =>
        round < 2 ? 0 : (int)Math.Min(int.MaxValue, (long)round + (whitecar ? 2 : 0));
}
