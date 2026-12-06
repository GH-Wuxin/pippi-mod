namespace Pippi.PippiCode.Monsters;

internal readonly record struct HiveEliteRules(FirstActRules Base)
{
    public int PlateHp => Base.Hp(159, 292);
    public int CherryHp => Base.Hp(34, 55);
    public int Catch => Base.Hit(16, 22);
    public int MealGain => Base.Tier(4, 6);
    public int Pounce(bool fed) => fed ? Base.Hit(10, 14) : Base.Hit(14, 20) + (Base.White ? 1 : 0);
    public int Graze => Base.Hit(12, 16);
    public int Bites(bool fed) => !fed ? 2 : Base.White ? 4 : 3;
    public int Guard => Base.Tier(15, 21);
    public int TossGain => Base.Tier(2, 3);

    public int CursorHp => Base.Hp(184, 325);
    public int Point => Base.Hit(20, 27);
    public int Stream => Base.Hit(7, 10);
    public int StreamHits => Base.White ? 4 : 3;
    public int Tap => Base.Hit(10, 14);
    public int Jump => Base.Hit(16, 23);
    public int FinaleGain => Base.Tier(3, 5);
    public int Limit => Base.Tier(3, 4);
    public int Step => Base.White ? 2 : 1;
    public int Add(int fire) => Math.Min(Limit, fire + Step);
    public (int Fire, int Strength) Resolve(int fire, bool lostHp) =>
        lostHp ? (Add(fire), FinaleGain) : (0, -fire);
}
