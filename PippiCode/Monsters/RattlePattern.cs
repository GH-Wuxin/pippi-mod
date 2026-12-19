namespace Pippi.PippiCode.Monsters;

internal enum DrumSide { Either, Red, Blue }

internal readonly record struct RattleRules(FirstActRules Tier)
{
    internal int Health => Tier.Hp(124,158);
    internal int Opening => Tier.Hit(13,16);
    internal int Roll => Tier.Hit(5,6);
    internal int Strikes => Tier.White ? 4 : 3;
    internal int Goal => 3;
    internal int Dazed => Tier.White ? 2 : 1;
}

// Knots are shared, but a player's next colour depends only on their own manual plays.
internal sealed class RattlePattern
{
    private readonly Dictionary<ulong,DrumSide> last = new();
    internal int Count { get; private set; }
    internal int Left => 3-Count;
    internal int Hits => 2+Left;
    internal bool Tangled => Left==0;
    internal DrumSide Next(ulong player) => last.GetValueOrDefault(player) switch
    {
        DrumSide.Red => DrumSide.Blue, DrumSide.Blue => DrumSide.Red, _ => DrumSide.Either
    };

    internal bool Tap(ulong player, DrumSide side)
    {
        if (side==DrumSide.Either || Tangled || last.GetValueOrDefault(player)==side) return false;
        if (Next(player)==side) Count++;
        last[player]=side;
        return true;
    }
}
