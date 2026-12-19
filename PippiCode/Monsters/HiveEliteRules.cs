namespace Pippi.PippiCode.Monsters;

internal readonly record struct HiveEliteRules(FirstActRules Base)
{
    public int PlateHp => Base.Hp(159,292);
    public int CherryHp => Base.Hp(20,32);
    public int Catch => Base.Hit(16,22);
    public int Pounce => Base.Hit(11,15);
    public int Graze => Base.Hit(12,16);
    public int Bites(bool fed) => (Base.White ? 3 : 2)+(fed?1:0);
    public int Guard => Base.Tier(15,21);
    public int CursorHp => Base.Hp(184,325);
    public int Point => Base.Hit(14,19);
    public int Stream => Base.Hit(5,7);
    public int StreamHits => Base.White ? 4 : 3;
    public int Tap => Base.Hit(7,9);
    public int Limit => StreamHits;
    public int FinaleHits(int leaks) => 2+Math.Clamp(leaks,0,StreamHits);
}
