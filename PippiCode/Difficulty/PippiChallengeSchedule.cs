namespace Pippi.PippiCode.Difficulty;

/// <summary>Combat rounds are one-based. Round zero is combat setup, not a turn.</summary>
internal static class PippiChallengeSchedule
{
    internal static bool DoubleTime(int round) => round > 0 && round % 3 == 2;
    internal static bool Nightcore(int round) => round > 0 && round % 3 == 1;
    internal static bool Hidden(int round) => HiddenShield(round, thirdForm: false);
    internal static bool HiddenShield(int round, bool thirdForm) => round > 0 && (((round & 1) == 0) == thirdForm);
    internal static int HiddenLayer(int maxHp) => Math.Max(1, (int)((long)maxHp * 8 / 100));
    internal static int HiddenNextLayer(int previous) => previous / 2;
    internal static int HiddenAbsorb(int remaining, decimal damageAfterNativeBlock) =>
        (int)Math.Min(remaining, Math.Floor(Math.Max(0m, damageAfterNativeBlock)));
}
