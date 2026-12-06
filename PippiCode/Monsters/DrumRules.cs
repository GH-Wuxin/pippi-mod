namespace Pippi.PippiCode.Monsters;

internal static class DrumRules
{
    internal const string Don = "DON_MOVE", Gather = "GATHER_MOVE", BigDon = "BIG_DON_MOVE";
    internal const string Brace = "BRACE_MOVE", Kats = "KATS_MOVE", Rim = "RIM_MOVE";
    internal const int Strength = 2;

    internal static int Health(bool blue, bool light, bool tough) =>
        (blue ? 20 : 23) + (light ? 0 : 3) + (tough ? 2 : 0);

    internal static int Single(bool light, bool deadly) => (light ? 5 : 6) + (deadly ? 1 : 0);
    internal static int Heavy(bool light, bool deadly) => (light ? 9 : 11) + (deadly ? 1 : 0);
    internal static int KatDamage(bool deadly) => deadly ? 4 : 3;
    internal static int KatCount(bool whitecar) => whitecar ? 3 : 2;
    internal static int Block(bool light) => light ? 4 : 5;
}
