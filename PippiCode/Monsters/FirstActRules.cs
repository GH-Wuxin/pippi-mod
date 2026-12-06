namespace Pippi.PippiCode.Monsters;

// Only base values live here. Creature creation, move Block and damage keep the
// game's party, HR, Strength and status modifiers.
internal readonly record struct FirstActRules(bool Light, bool White, bool Tough, bool Deadly)
{
    internal int Tier(int light, int normal) => Light ? light : normal;
    internal int Hp(int light, int normal) => (int)Math.Round(Tier(light, normal) * (Tough ? 1.08m : 1m));
    internal int Hit(int light, int normal) => Tier(light, normal) + (Deadly ? 1 : 0);
    internal int DoubleHits => White ? 3 : 2;
    internal int Layers => White ? 6 : 4;
    internal int Support => White ? 2 : 1;
    internal int CloverStrength => Tier(2, 3) + (White ? 2 : 0);
    internal int Finale => White ? Hit(12, 15) : Hit(24, 29);
    internal int FinaleHits => White ? 2 : 1;
}
