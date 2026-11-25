using Pippi.PippiCode.Character;
using Pippi.PippiCode.Difficulty;

int checks = 0;
void Equal<T>(T actual, T expected, string scenario) where T : IEquatable<T>
{
    checks++;
    if (!actual.Equals(expected))
        throw new InvalidOperationException($"{scenario}: expected {expected}, got {actual}");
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

foreach (var (bpm, reduction, floor, protect, expected) in new (int, int, int, bool, int)[]
{
    (450, 0, 120, false, 390), (300, 0, 120, false, 240), (299, 0, 120, false, 269),
    (150, 0, 120, false, 120), (120, 0, 120, false, 120), (100, 0, 120, false, 100),
    (450, 5, 120, false, 395), (450, 10, 120, false, 400), (450, 15, 120, false, 405),
    (250, 0, 222, false, 222), (222, 0, 222, false, 222),
    (450, 0, 120, true, 450), (299, 0, 120, true, 299)
}) Equal(PippiBalanceRules.BpmAfterNaturalDecay(bpm, reduction, floor, protect), expected, $"Natural decay at {bpm}");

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
foreach (var (act, expected) in new [] {(0, "0,2,0,2,0,2,0,0,0"), (1, "1,0,0,3,0,5,0,0,0"), (2, "3,0,5,0,7,0,9,0,11")})
    Equal(string.Join(",", Enumerable.Range(1,9).Select(r => PippiChallengeSchedule.WhitecarStrength(act, r))), expected, $"Whitecar STR act {act+1}");
Equal(string.Join(",", Enumerable.Range(0,9).Select(i => PippiChallengeSchedule.WhitecarShieldLayer(100,i))), "20,16,12,8,4,2,1,0,0", "Whitecar layers");
Equal(string.Join(",", Enumerable.Range(0,8).Select(i => PippiChallengeSchedule.WhitecarShieldLayer(7,i))), "1,1,1,1,1,1,1,0", "tiny enemy exhaustion");
Equal(PippiChallengeSchedule.WhitecarShieldLayer(12000,0), 2400, "large third-act boss opening");
Equal(PippiChallengeSchedule.WhitecarShieldLayer(int.MaxValue,0), 429496729, "no integer overflow");
foreach (var (act,normal,wc) in new[] {(0,1.02m,1.03m),(1,1.05m,1.07m),(2,1.08m,1.10m)})
{
    Equal(PippiChallengeSchedule.GrowthPerFloor(act,false),normal,"ordinary HR is unchanged");
    Equal(PippiChallengeSchedule.GrowthPerFloor(act,true),wc,"Whitecar HR");
}

Console.WriteLine($"PASS: {checks} balance-rule checks. These tests do not execute the game engine.");
