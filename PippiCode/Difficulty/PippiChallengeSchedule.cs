namespace Pippi.PippiCode.Difficulty;

/// <summary>Combat rounds are one-based. Round zero is combat setup, not a turn.</summary>
internal static class PippiChallengeSchedule
{
    internal static bool DoubleTime(int round) => round > 0 && round % 3 == 2;
    internal static bool Nightcore(int round) => round > 0 && round % 3 == 1;
    internal static bool Hidden(int round) => round > 0 && round % 2 == 1;
}
