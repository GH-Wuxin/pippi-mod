namespace Pippi.PippiCode.Monsters;

internal enum DrumSide { Either, Red, Blue }

internal readonly record struct RattleRules(FirstActRules Tier)
{
    internal int Health => Tier.Hp(124,158);
    internal int Opening => Tier.Hit(13,16);
    internal int Roll => Tier.Hit(5,6);
    internal int Strikes => Tier.White ? 4 : 3;
    internal int Finish(bool tangled) => tangled ? Tier.Hit(18,24) : Tier.Hit(29,37);
    internal int Gain => Tier.Tier(2,3);
    internal int Goal => Tier.Tier(4,5) + (Tier.White ? 1 : 0);
    internal int Echo => Tier.Hit(4,6);
    internal int Bounce => Tier.Hit(8,10);
    internal int Dazed => Tier.White ? 2 : 1;
}

// One instance per monster and three-move cycle. The actual combat hooks on
// each peer supply the player ID. Only the label reads the local player's ID.
internal sealed class RattlePattern(int perPlayer, IEnumerable<ulong> living)
{
    private readonly HashSet<ulong> seats = new(living);
    private readonly Dictionary<ulong,DrumSide> last = new();
    internal int Goal => perPlayer * Math.Max(1,seats.Count);
    internal int Count { get; private set; }
    internal int Left => Math.Max(0,Goal-Count);
    internal bool Tangled => Left == 0;
    internal DrumSide Next(ulong player) => last.GetValueOrDefault(player) switch
    {
        DrumSide.Red => DrumSide.Blue,
        DrumSide.Blue => DrumSide.Red,
        _ => DrumSide.Either
    };

    private readonly Dictionary<ulong,int> extra = new();
    internal int Extra(ulong id) => extra.GetValueOrDefault(id);
    internal void NewTurn() => extra.Clear();

    internal (int Pins,int Beats,DrumSide Next) Preview(ulong player,DrumSide side)
    {
        if (side==DrumSide.Either) return (Count,Extra(player),Next(player));
        bool repeat=last.GetValueOrDefault(player)==side;
        return (Math.Clamp(Count+(repeat?-1:1),0,Goal),Math.Min(2,Extra(player)+(repeat?1:0)),
            side==DrumSide.Red?DrumSide.Blue:DrumSide.Red);
    }

    internal bool WeakensOnTap(ulong player, DrumSide side) =>
        Tangled && seats.Contains(player) && side != DrumSide.Either && last.GetValueOrDefault(player) != side;

    internal bool Tap(ulong player, DrumSide side)
    {
        if (side==DrumSide.Either) return false;
        var next=Preview(player,side);
        Count=next.Pins;
        extra[player]=next.Beats;
        last[player]=side;
        return true;
    }

    internal bool LostPlayer(ulong player)
    {
        if(!seats.Remove(player))return false;
        Count=Math.Min(Count,Goal);
        return true;
    }
}
