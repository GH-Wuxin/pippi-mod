namespace Pippi.PippiCode.Monsters;

internal readonly record struct MenuRules(FirstActRules Tier, bool Dread)
{
    internal int Health => Tier.Hp(235,306);
    internal int Play => Tier.Hit(8,10);
    internal int Hits => Tier.White ? 3 : 2;
    internal int Edit => Tier.Hit(12,16);
    internal int Wounds => Tier.White ? 2 : 1;
    internal int Block => Tier.Tier(14,18);
    internal int Strength => Tier.Tier(2,3)+(Dread?1:0);
    internal int Vigor => Tier.White ? Tier.Tier(7,9) : Tier.Tier(5,7);
    internal int Exit => Tier.White ? Tier.Hit(17,22) : Tier.Hit(30,39);
    internal int ExitHits => Tier.White ? 2 : 1;
    internal int Click => Tier.Hit(9,12);
    internal const string PlayId="PLAY_MOVE",EditId="EDIT_MOVE",OptionsId="OPTIONS_MOVE",ClickId="CLICK_MOVE",ExitId="EXIT_MOVE";
    internal string First => Dread ? EditId : PlayId;
    internal static int Index(string id) => id switch { PlayId=>0, EditId=>1, OptionsId=>2, _=>-1 };
    internal static string Next(string id) => id switch
    {
        PlayId=>EditId, EditId=>OptionsId, OptionsId=>PlayId,
        _=>throw new ArgumentOutOfRangeException(nameof(id))
    };
}

// Values passed to the native power command before any multiplayer scaling.
internal readonly record struct DominionRules(bool Light,bool White)
{
    internal string TextKey=>White?"dominionWhite":Light?"dominionLight":"dominion";
    internal int Regen=>White?18:Light?8:15;
    internal int Plating=>White?5:Light?2:3;
    internal bool Ritual(int round)=>round>0 && (White || (Light ? round is 1 or 3 : round<=3));
}
