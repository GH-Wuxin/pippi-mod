namespace Pippi.PippiCode.Monsters;

// Unmodified values. The game's attack and max HP paths apply combat modifiers,
// party scaling and HR exactly once.
internal static class ApproachBugRules
{
    internal const string Tap = "TAP_MOVE";
    internal const string Close = "CLOSE_MOVE";
    internal const string Perfect = "PERFECT_MOVE";

    internal static int Health(bool light, bool tough) =>
        (light, tough) switch { (true, false) => 43, (true, true) => 46, (false, false) => 49, _ => 53 };

    internal static int TapDamage(bool light, bool deadly) => (light ? 6 : 7) + (deadly ? 1 : 0);
    internal static int PerfectDamage(bool light, bool deadly) => (light ? 12 : 14) + (deadly ? 1 : 0);
    internal static int Strength(bool whitecar) => whitecar ? 4 : 2;
}
