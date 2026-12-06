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
    Equal(elite.CherryHp,EliteHp(light?34:55),"fruit "+mode);
    Equal(elite.CursorHp,EliteHp(light?184:325),"cursor "+mode);
    Equal(elite.Pounce(false)*elite.Bites(false),((light?14:20)+(whitecar?1:0)+bonus)*2,"denied meal");
    Equal((elite.Pounce(true)+elite.MealGain)*elite.Bites(true),
        (light?(whitecar?56:42):(whitecar?80:60))+bonus*(whitecar?4:3),"first fed pounce");
    Equal(elite.Guard,light?15:21,"toss block");
    Equal(elite.TossGain,light?2:3,"toss gain");
    Equal(elite.Catch,(light?16:22)+bonus,"catch");
    Equal(elite.Point,(light?20:27)+bonus,"point and echo");
    Equal(elite.StreamHits,whitecar?4:3,"stream hits");
    Equal(elite.FinaleGain,light?3:5,"finale strength");
    int fire=elite.Add(elite.Add(0));
    Equal(fire,whitecar?(light?3:4):2,"first finale flames");
    Equal(elite.Tap*fire+2*elite.Jump,(light?(whitecar?62:52):(whitecar?102:74))+bonus*(fire+2),"first finale");
    Equal(elite.Resolve(fire,false).Strength,-fire,"MISS can turn strength negative");
    Equal(elite.Resolve(fire,false).Fire,0,"MISS clears");
    Equal(elite.Resolve(fire,true).Fire,Math.Min(elite.Limit,fire+elite.Step),"repeat with more fire");
    Equal(elite.Resolve(elite.Limit,true).Strength,light?3:5,"strength even at cap");
    var oni = new RattleRules(rules);
    var hive = new SecondActRules(rules);
    Equal(hive.LinkedHits(false),1,"broken fruit link / lone drum");
    Equal(hive.LinkedHits(true),whitecar?3:2,"partner bonus");
    Equal(hive.BananaBlock,light?13:17,"each catcher");
    Equal(hive.RollHit,(light?3:4)+bonus,"per beat");
    Equal(hive.KeyBlock,light?9:13,"X release");
    Equal(hive.KeyVigor,whitecar?2:1,"Z release");
    Equal(hive.SoloHit(true),(light?7:9)+bonus,"X solo");
    Equal(hive.SoloHit(false),(light?5:7)+bonus,"Z solo");
    Equal(hive.DrumTap(true),(light?9:12)+bonus,"opening rim");
    Equal(hive.DrumTap(false),(light?8:11)+bonus,"opening don");
    Equal(hive.DrumBlock,light?7:9,"blue guard");
    Equal(hive.ReturnStrength,whitecar?(light?3:4):0,"fresh ghost strength");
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
        Equal((hive.Hit(11,16)+hive.Tier(3,5))*hive.Beats+hive.Hit(11,16),
            light?(whitecar?53:39):(whitecar?79:58),"giant and grub round 2");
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
    Equal(oni.Roll*oni.Strikes,((light?5:6)+bonus)*(whitecar?4:3),"drum roll");
    Equal(oni.Finish(false),(light?29:37)+bonus,"full finish");
    Equal(oni.Finish(true),(light?18:24)+bonus,"tangled finish");
    Equal(oni.Gain,light?2:3,"gain");
    Equal(oni.Goal,(light?4:5)+(whitecar?1:0),"goal");
    foreach(int seats in new[]{1,2,3,4})
    {
        var ids=Enumerable.Range(1,seats).Select(i=>(ulong)i).ToArray();
        var r=new RattlePattern(oni.Goal,ids);
        Equal(r.Goal,oni.Goal*seats,"per-player target");
        for(int beat=0;beat<oni.Goal;beat++)
        foreach(var id in ids)
        {
            var color=(beat+(int)id)%2==0?DrumSide.Blue:DrumSide.Red;
            Equal(r.Next(id)==(beat==0?DrumSide.Either:color),true,"individual next color");
            Equal(r.Tap(id,color),true,"independent alternating play");
            Equal(r.Tap(id,DrumSide.Either),false,"ignore other card types");

        }
        Equal(r.Tangled,true,"lock on final beat");
        var repeat=r.Next(1)==DrumSide.Red?DrumSide.Blue:DrumSide.Red;
        Equal(r.Preview(1,repeat).Pins,r.Goal-1,"hover shows loose");
        Equal(r.Tangled,true,"preview not committed");
        r.Tap(1,repeat);
        Equal(r.Tangled,false,"reopen");
        Equal(r.Extra(1),1,"personal extra");Equal(r.Extra(2),0,"no teammate hit");
        r.Tap(1,r.Next(1));
        Equal(r.Extra(1),1,"retie retains echo");
        for(int i=0;i<5;i++)r.Tap(1,repeat);
        Equal(r.Extra(1),2,"cap");
        r.NewTurn();Equal(r.Extra(1),0,"new turn");
        while(!r.Tangled)r.Tap(1,r.Next(1));
        Equal(r.Left,0,"no overfill");
    }
    var shared=new RattlePattern(oni.Goal,new ulong[]{1,2,3});
    shared.Tap(1,DrumSide.Red);
    shared.Tap(2,DrumSide.Red);
    shared.LostPlayer(2);
    Equal(shared.Left,oni.Goal*2-2,"death lowers target and preserves progress");
    Equal(shared.Tap(2,DrumSide.Blue),true,"revived player can contribute");
    Equal(shared.LostPlayer(2),false,"no double discount");
    while(shared.Count<oni.Goal)shared.Tap(1,shared.Next(1));
    shared.LostPlayer(3);
    Equal(shared.Tangled,true,"party reduction can lock the finish");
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

foreach (var (combo, expected) in new (int, decimal)[]
{
    (0, 1m), (9, 1m), (10, 1.01m), (500, 1.5m), (999, 1.99m),
    (1000, 2m), (1001, 2m), (10000, 2m), (int.MaxValue, 2m)
}) Equal(PippiBalanceRules.ComboMultiplier(combo), expected, $"Combo multiplier at {combo}");

foreach (var (combo, peak, lazer, expected) in new (int, int, bool, int)[]
{
    (0, 0, false, 0), (1, 1, false, 0), (9, 9, false, 7), (100, 100, false, 80),
    (600, 600, false, 480), (1000, 1000, false, 880), (2000, 2000, false, 1880),
    (600, 1000, false, 500), (500, 1000, false, 500),
    (400, 1000, false, 320), (0, 1000, false, 0), // Active payment never refunded by an injury.
    (1000, 1000, true, 980), (500, 1000, true, 500), (400, 1000, true, 380)
}) Equal(PippiBalanceRules.ComboAfterInjury(combo, peak, lazer), expected, $"Injury at {combo}/{peak}, Lazer={lazer}");

for (int peak = 0; peak <= 2500; peak += 10)
for (int combo = 0; combo <= peak; combo += 7)
{
    int next = PippiBalanceRules.ComboAfterInjury(combo, peak, false);
    Equal(next <= combo, true, "Injury cannot refund resources");
    Equal(combo - next <= 120, true, "Injury loss cap");
    Equal(next >= 0, true, "Combo stays nonnegative");
}

foreach (var (peak, expected) in new (int, int)[] { (120, 0), (150, 0), (179, 0), (180, 1), (449, 9), (450, 10), (900, 10) })
    Equal(PippiBalanceRules.GrowthTier(peak), expected, $"Peak growth at {peak}");
Equal(PippiBalanceRules.Growth(0, 150), 0, "Act I cold start");
Equal(PippiBalanceRules.Growth(2, 150), 12, "Act III cold start");
Equal(PippiBalanceRules.Growth(2, 450), 42, "Act III mature growth");
// Required defensive checkpoints before native debuffs, excluding the separate manual-play shields.
int g = PippiBalanceRules.Growth(2, 450);
Equal(9 + g / 2 + 6, 36, "Defend+ mature block");
Equal(18 + g + 6, 66, "Low AR+ mature block");
Equal((int)Math.Floor((18 + g + 6) * .75m), 49, "Low AR+ under Frail");
Equal((int)Math.Floor((3 + g + 6) * .75m) + 3 * (int)Math.Floor((3 + 6) * .75m), 56, "Stack+ grants G only on first native segment");
Equal(20 * (int)Math.Floor((1 + 6) * .75m), 100, "My Love+ keeps Dexterity per segment, without G");

foreach (var (bpm, reduction, waived, expected) in new (int, int, bool, int)[]
{
    (120, 0, false, 0), (199, 0, false, 0), (200, 0, false, 15), (299, 0, false, 15),
    (300, 0, false, 35), (600, 0, false, 35), (200, 5, false, 10), (300, 10, false, 25),
    (200, 15, false, 0), (299, 40, false, 0), (200, 0, true, 0), (600, 0, true, 0)
}) Equal(PippiBalanceRules.BpmPlayCost(bpm, reduction, waived), expected, $"Card BPM cost at {bpm}");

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
