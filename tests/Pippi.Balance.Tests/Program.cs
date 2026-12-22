using Pippi.PippiCode.Character;
using Pippi.PippiCode.Difficulty;
using Pippi.PippiCode.Monsters;

int checks = 0;
void Equal<T>(T actual, T expected, string scenario) where T : IEquatable<T>
{
    checks++;
    if (!actual.Equals(expected))
        throw new InvalidOperationException($"{scenario}: expected {expected}, got {actual}");
}

foreach (bool light in new[] { true, false })
foreach (bool whitecar in new[] { true, false })
foreach (int ascension in new[] { 0, 8, 9, 10 })
{
    string mode = $"Approach Bug light={light}, whitecar={whitecar}, A{ascension}";
    int hp = light ? 43 : 49;
    int bonus = ascension >= 9 ? 1 : 0;
    var rules = new FirstActRules(light,whitecar,ascension>=8,ascension>=9);
    var elite = new HiveEliteRules(rules);
    int EliteHp(int n) => (int)Math.Round(n*(ascension>=8?1.08m:1m));
    Equal(elite.PlateHp,EliteHp(light?159:292),"platter "+mode);
    Equal(elite.CherryHp,EliteHp(light?20:32),"fruit "+mode);
    Equal(elite.CursorHp,EliteHp(light?184:325),"cursor "+mode);
    Equal(elite.Pounce,(light?11:15)+bonus,"pounce");
    Equal(elite.Bites(false),whitecar?3:2,"denied meal");
    Equal(elite.Bites(true)-elite.Bites(false),1,"meal adds a single hit");
    Equal(elite.Guard,light?15:21,"toss block");
    Equal(elite.Catch,(light?16:22)+bonus,"catch");
    Equal(elite.Point,(light?14:19)+bonus,"point");
    Equal(elite.StreamHits,whitecar?4:3,"stream hits");
    Equal(elite.Stream,(light?5:7)+bonus,"stream");
    Equal(elite.FinaleHits(0),2,"all blocked");
    Equal(elite.FinaleHits(2)*elite.Tap,4*((light?7:9)+bonus),"two leaks");
    Equal(elite.FinaleHits(99),2+elite.StreamHits,"one per stream hit");
    var oni = new RattleRules(rules);
    var hive = new SecondActRules(rules);
    Equal(hive.LinkedHits(false),1,"broken fruit link / lone drum");
    Equal(hive.LinkedHits(true),whitecar?3:2,"partner bonus");
    Equal(hive.BananaBlock,light?13:17,"each catcher");
    Equal(hive.RollHit,(light?3:4)+bonus,"per beat");
    Equal(hive.KeyBlock,light?9:13,"X release");
    Equal(hive.KeyVigor,whitecar?2:1,"Z release");
    Equal(hive.DrumTap(true),(light?9:12)+bonus,"opening rim");
    Equal(hive.DrumTap(false),(light?8:11)+bonus,"opening don");
    Equal(hive.DrumBlock,light?7:9,"blue guard");
    int length=3;
    foreach(int expected in whitecar?new[]{5,7,7,7,7}:new[]{4,5,6,7,7})
    {
        length=hive.Longer(length);
        Equal(length,expected,"drumroll progression");
    }
    foreach(int max in new[]{1,57,98,61,106,136,235,499,1175})
        Equal(hive.ReturnHealth(max),(max*(whitecar?55:35)+99)/100,"round up existing maximum once");
    if(ascension==0)
    {
        int linked=(hive.Hit(6,8)+hive.Tier(2,3))*hive.LinkedHits(true);
        Equal(linked+hive.Hit(11,15),light?(whitecar?35:27):(whitecar?48:37),"pair round 2");
        Equal(linked+hive.Hit(11,15)+hive.Hit(7,10)+hive.Climb*(whitecar?2:1),
            light?(whitecar?48:37):(whitecar?66:51),"pack round 2");
        Equal(hive.Hit(6,9)*hive.Beats+hive.Hit(11,16),
            light?(whitecar?29:23):(whitecar?43:34),"giant and grub round 2");
    }
    foreach(bool dread in new[]{false,true})
    {
        var menu=new MenuRules(rules,dread);
        Equal(menu.Health,ascension>=8?(light?254:330):(light?235:306),"menu HP");
        Equal(menu.First,dread?"EDIT_MOVE":"PLAY_MOVE","opening button");
        Equal(MenuRules.Next(MenuRules.Next(MenuRules.Next(menu.First))),menu.First,"wrap before Exit");
        Equal(menu.Play*menu.Hits,((light?8:10)+bonus)*(whitecar?3:2),"Play total");
        Equal(menu.Edit,(light?12:16)+bonus,"Edit");
        Equal(menu.Click,(light?9:12)+bonus,"single click");
        Equal(menu.Wounds,whitecar?2:1,"wound count");
        Equal(menu.Block,light?14:18,"Options block");
        Equal(menu.Strength,(light?2:3)+(dread?1:0),"Exit strength");
        Equal(menu.Vigor,(whitecar?2:0)+(light?5:7),"Dread does not increase Vigor");
        var field=new DominionRules(light,whitecar);
        Equal(field.Regen,whitecar?18:light?8:15,"regen");
        Equal(field.Plating,whitecar?5:light?2:3,"plating");
        Equal(field.TextKey,whitecar?"dominionWhite":light?"dominionLight":"dominion","field tooltip tier");
        for(int round=0;round<=12;round++)
            Equal(field.Ritual(round),round>=1&&(whitecar||round==1||round==3||(!light&&round==2)),"ritual schedule");
        int enhanced=light?(whitecar?48:35):(whitecar?62:46);
        Equal((menu.Exit+menu.Vigor)*menu.ExitHits,enhanced+menu.ExitHits*bonus,"Exit after Options");
    }
    Equal(oni.Health,ascension>=8?(light?134:171):(light?124:158),"rattle HP");
    Equal(oni.Opening,(light?13:16)+bonus,"opening");
    foreach (int seats in new[] { 1, 2, 3, 4 })
    {
        var pattern = new RattlePattern(seats);
        Equal(oni.Roll*oni.Strikes(seats),((light?5:6)+bonus)*((whitecar?4:3)+(seats>=3?1:0)),"drum roll");
        Equal(pattern.Goal,new[]{3,5,7,9}[seats-1],"party goal");
        for (ulong seat=1; seat<=(ulong)seats; seat++)
        {
            pattern.Tap(seat,DrumSide.Red);
            pattern.Tap(seat,DrumSide.Blue);
            pattern.Tap(seat,DrumSide.Red);
        }
        Equal(pattern.Hits,3,"two switches per seat leave one knot");
        pattern.Tap(1,DrumSide.Blue);
        Equal(pattern.Hits,2,"full party lock");
        pattern.Reset();
        Equal(pattern.Hits,2+pattern.Goal,"next cycle restores all knots");
        Equal(pattern.Next(1)==DrumSide.Either,true,"next cycle clears seat history");
    }
    var r=new RattlePattern();
    Equal(r.Hits,5,"fresh finish");
    Equal(r.Tap(1,DrumSide.Red),true,"remember first color");
    Equal(r.Tap(1,DrumSide.Red),false,"no penalty on repeats");
    r.Tap(1,DrumSide.Blue);
    r.Tap(1,DrumSide.Either);
    r.Tap(1,DrumSide.Red);
    Equal(r.Hits,3,"strike strike defend power strike");
    r.Tap(2,DrumSide.Blue);
    Equal(r.Count,2,"team shares knots but not last color");
    r.Tap(2,DrumSide.Red);
    Equal(r.Hits,2,"team locks three knots");
    Equal(r.Tap(1,DrumSide.Blue),false,"no overfill");
    Equal(r.Tangled,true,"locked until finish");
    foreach (var (l,n) in new[] { (47,54),(11,13),(67,80),(22,26),(20,24),(23,27),(25,29),(68,81) })
        Equal(rules.Hp(l,n),(int)Math.Round((light?l:n)*(ascension>=8?1.08m:1m)), "first act HP");
    Equal(rules.DoubleHits,whitecar?3:2,"bite and clap hits");
    Equal(rules.Layers,whitecar?6:4,"stack height");
    Equal(rules.Support,whitecar?2:1,"whistle and polish");
    Equal((rules.Finale+rules.CloverStrength)*rules.FinaleHits,
        (light?(whitecar?32:26):(whitecar?40:32))+bonus*(whitecar?2:1),"survival finale");
    int bite = rules.Hit(6,7)+rules.Tier(1,2)+rules.Support*3;
    Equal(bite*rules.DoubleHits+rules.Hit(3,3),
        (light?(whitecar?42:23):(whitecar?48:27))+bonus*(whitecar?4:3),"nest turn three");
    int strength = ApproachBugRules.Strength(whitecar);
    Equal(ApproachBugRules.Health(light, ascension >= 8),
        ascension >= 8 ? (int)Math.Round(hp * 1.08m) : hp, mode + " max HP");
    Equal(ApproachBugRules.TapDamage(light, ascension >= 9), (light ? 6 : 7) + bonus, mode + " tap");
    Equal(strength, whitecar ? 4 : 2, mode + " strength");
    Equal(ApproachBugRules.PerfectDamage(light, ascension >= 9) + strength,
        (light ? (whitecar ? 16 : 14) : (whitecar ? 18 : 16)) + bonus, mode + " first 300");

    string drums = $"Drums light={light}, whitecar={whitecar}, A{ascension}";
    foreach (bool blue in new[] { false, true })
    {
        int baseHp = blue ? (light ? 20 : 23) : (light ? 23 : 26);
        Equal(DrumRules.Health(blue, light, ascension >= 8),
            (int)Math.Round(baseHp * (ascension >= 8 ? 1.08m : 1m)), drums + " health");
    }
    Equal(DrumRules.Single(light, ascension >= 9), (light ? 5 : 6) + bonus, drums + " Don and Rim");
    Equal(DrumRules.KatDamage(ascension >= 9) * DrumRules.KatCount(whitecar),
        (3 + bonus) * (whitecar ? 3 : 2), drums + " Kat Kat");
    Equal(DrumRules.Block(light), light ? 4 : 5, drums + " brace per ally");
    Equal(DrumRules.Heavy(light, ascension >= 9) + DrumRules.Strength + DrumRules.Single(light, ascension >= 9),
        (light ? 16 : 19) + 2 * bonus, drums + " third round before post-hit Strength");
}

int carry = 0;
foreach (var (gained, draws, left) in new[] { (30,0,30), (60,0,90), (20,1,10), (360,3,70), (230,3,0) })
{
    Equal(PippiBalanceRules.ComboDraws(gained, ref carry), draws, $"Draws for {gained}");
    Equal(carry, left, $"Remainder after {gained}");
}
for (int bpm = 0; bpm <= 1000; bpm++)
foreach (int floor in new[] { 0, 222 })
foreach (int printed in new[] { 0, 20, 40, 100 })
{
    int energy = PippiBalanceRules.AvailableEnergy(bpm, floor, printed);
    int after = bpm - energy * 50;
    Equal(energy >= 0, true, "No negative credit");
    Equal(energy == 0 || (after >= 150 && after - printed >= floor), true, "Protect meter and card payments");
    Equal(after - 50 < 150 || after - 50 - printed < floor, true, "Full usable reserve");
}
foreach (var (bpm, energy) in new[] { (150,0), (199,0), (200,1), (300,3), (400,5), (600,9), (1000,17) })
    Equal(PippiBalanceRules.AvailableEnergy(bpm), energy, $"Reserve at {bpm}");

foreach (var (peak, expected) in new (int, int)[] { (120, 0), (150, 0), (179, 0), (180, 1), (449, 9), (450, 10), (900, 10) })
    Equal(PippiBalanceRules.GrowthTier(peak), expected, $"Peak growth at {peak}");
foreach(int act in new[] {0,1,2,3})
foreach(int peak in new[] {0,120,180,450,600,1000,int.MaxValue})
    Equal(PippiBalanceRules.Growth(act,peak), 0, $"Retired shield growth at act={act}, peak={peak}");
// Native Dexterity/Frail still apply to every shield segment.
Equal((int)Math.Floor((18 + 6) * .75m), 18, "Low AR+ native Frail and Dexterity");
Equal(4 * (int)Math.Floor((3 + 6) * .75m), 24, "Stack+ native modifiers on all segments");

// Compare actual active rounds rather than only testing positive examples.
var roundRange = Enumerable.Range(-2, 15).ToArray();
Equal(string.Join(",", roundRange.Where(PippiChallengeSchedule.DoubleTime)), "2,5,8,11", "DT rounds through 12");
Equal(string.Join(",", roundRange.Where(PippiChallengeSchedule.Nightcore)), "1,4,7,10", "NC rounds through 12");
Equal(string.Join(",", roundRange.Where(PippiChallengeSchedule.Hidden)), "1,3,5,7,9,11", "HD rounds through 12");

// The formula never stops after a short opening window, nor overflows at high round numbers.
Equal(PippiChallengeSchedule.DoubleTime(int.MaxValue - 2), true, "DT long-run schedule");
Equal(PippiChallengeSchedule.Nightcore(int.MaxValue), true, "NC long-run schedule");
Equal(PippiChallengeSchedule.Hidden(int.MaxValue), true, "HD long-run schedule");
Equal(PippiChallengeSchedule.Hidden(int.MaxValue - 1), false, "HD long-run off-round");
Equal(PippiChallengeSchedule.HiddenShield(0, true), false, "no phase-3 setup shield");
Equal(PippiChallengeSchedule.HiddenShield(2, true), true, "phase-3 even shield");
Equal(PippiChallengeSchedule.HiddenShield(3, true), false, "phase-3 odd off");
Equal(PippiChallengeSchedule.HiddenLayer(12), 1, "minimum first layer");
Equal(PippiChallengeSchedule.HiddenLayer(99), 7, "8 percent floored");
Equal(PippiChallengeSchedule.HiddenLayer(int.MaxValue), 171798691, "HP percentage without overflow");
Equal(PippiChallengeSchedule.HiddenAbsorb(7, 30), 7, "one hit can consume only the current layer");
Equal(PippiChallengeSchedule.HiddenAbsorb(7, 4.9m), 4, "integer layer accounting");
Equal(PippiChallengeSchedule.HiddenAbsorb(7, -2), 0, "native block consumed the hit");
Equal(PippiChallengeSchedule.HiddenNextLayer(7), 3, "new layer only after completion");
Equal(PippiChallengeSchedule.HiddenNextLayer(3), 1, "last layer");
Equal(PippiChallengeSchedule.HiddenNextLayer(1), 0, "end after one breaks");

Equal(string.Join(",", roundRange.Where(r => PippiChallengeSchedule.DoubleTime(r, true))), "2,3,5,6,8,9,11,12", "Whitecar DT");
Equal(string.Join(",", roundRange.Where(r => PippiChallengeSchedule.Nightcore(r, true))), "1,2,4,5,7,8,10,11", "Whitecar NC");
foreach (var (act, expected) in new [] {(0, "1,0,1,0,1,0"), (1, "2,0,2,0,2,0"), (2, "3,0,3,0,3,0"), (3, "0,1,1,1,0,0")})
    Equal(string.Join(",", Enumerable.Range(1,6).Select(r => PippiChallengeSchedule.Strength(act, r))), expected, $"HR STR act {act+1}");
Equal(string.Join(",", Enumerable.Range(0,4).Select(i => PippiChallengeSchedule.WhitecarShieldLayer(100,i))), "8,4,2,0", "Whitecar layers");
Equal(string.Join(",", Enumerable.Range(0,4).Select(i => PippiChallengeSchedule.WhitecarShieldLayer(7,i))), "1,1,1,0", "small shields");
Equal(PippiChallengeSchedule.WhitecarShieldLayer(int.MaxValue,0), 171798691, "no integer overflow");
string[] whitecarStr = ["0,2,0,2,0,2,0,0,0,0", "1,0,0,3,0,5,0,0,0,0", "3,0,5,0,7,0,9,0,11,0", "0,4,5,6,7,8,9,10,11,12"];
for (int act=0; act<4; act++)
    Equal(string.Join(",", Enumerable.Range(1,10).Select(r => PippiChallengeSchedule.Strength(act,r,true))), whitecarStr[act], $"HR + Whitecar STR act {act+1}");
decimal[,] factors = {{2.25m,3m,6m},{5m,7m,9m},{8m,10m,12m},{1.5m,1.5m,1.5m}};
for(int act=0;act<4;act++)
    for(int band=0;band<3;band++)
        Equal(PippiChallengeSchedule.HealthFactor(act,band,true),act==3?12m:factors[act,band],"Whitecar HR room multiplier");
for (int act=0; act<4; act++)
    for (int band=0; band<3; band++)
        Equal(PippiChallengeSchedule.HealthFactor(act,band),factors[act,band],"fixed room multiplier");
Equal(PippiChallengeSchedule.BossShield(100,false),5,"ppy HD");
Equal(PippiChallengeSchedule.BossShield(100,true),8,"ppy HD Whitecar");
foreach (bool wc in new[]{false,true})
    for (int hp=1;hp<=101;hp++)
        Equal(PippiChallengeSchedule.CrossedLines(hp,101,wc),
            wc ? hp<=25?7:hp<=50?3:hp<=75?1:0 : hp<=33?3:hp<=67?1:0,"!ban thresholds on odd HP");
Equal(PippiChallengeSchedule.CrossedLines(75,100,true),1,"!ban exact quarter");
Equal(PippiChallengeSchedule.CrossedLines(50,100,true),3,"!ban exact half");
Equal(PippiChallengeSchedule.CrossedLines(25,100,true),7,"!ban crossing multiple lines");
Equal(PippiChallengeSchedule.CrossedLines(200,300,false),1,"!ban exact third");

Console.WriteLine($"PASS: {checks} balance-rule checks. These tests do not execute the game engine.");
