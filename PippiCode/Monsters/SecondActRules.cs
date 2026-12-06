namespace Pippi.PippiCode.Monsters;

internal readonly record struct SecondActRules(FirstActRules Base)
{
    public bool White => Base.White;
    public int Hp(int a,int b) => Base.Hp(a,b);
    public int Hit(int a,int b) => Base.Hit(a,b);
    public int Tier(int a,int b) => Base.Tier(a,b);
    public int Beats => White ? 3 : 2;
    public int LinkedHits(bool live) => live ? Beats : 1;
    public int Longer(int current) => Math.Min(7,current+(White?2:1));
    public int RollHit => Hit(3,4);
    public int Climb => Tier(3,4);
    public int BananaBlock => Tier(13,17);
    public int GhostGain => Tier(3,4);
    public int ReturnPercent => White?55:35;
    public int ReturnHealth(int max) => (int)Math.Ceiling(max*ReturnPercent/100m);
    public int ReturnStrength => White?GhostGain:0;
    public int DrumGain => Tier(3,4);
    public int DrumHp(bool blue) => blue?Hp(39,63):Hp(43,68);
    public int DrumTap(bool blue) => blue?Hit(9,12):Hit(8,11);
    public int DrumBlock => Tier(7,9);
    public int KeyBlock => Tier(9,13);
    public int KeyVigor => White?2:1;
    public int SoloHit(bool x) => x?Hit(7,9):Hit(5,7);
}
