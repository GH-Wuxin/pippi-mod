using Godot;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.ValueProps;
using MegaCrit.Sts2.Core.Combat.History.Entries;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Saves;
using MegaCrit.Sts2.Core.Settings;
using Pippi.PippiCode.Cards;

public static partial class ReplayCheck
{
    private sealed partial class CombatCheck
    {
        // Use the scene clock so fixed-fps recordings and realtime runs measure the same intervals.
        private async Task VerifyCardMotion(string suite, bool light)
        {
            var baseline = suite.EndsWith("-baseline");
            var fast = suite.EndsWith("-fast");
            var instant = suite.EndsWith("-instant");
            var native = suite.EndsWith("-native");
            var tree = (SceneTree)Engine.GetMainLoop();
            var rig = (Node2D)Owner.GetCreatureNode()!.Body!;
            var settings = SaveManager.Instance.PrefsSave;
            var solo = ModType("Settings.PippiAudioSettings").GetProperty("FastSolo")!;
            var oldFast = solo.GetValue(null);
            var oldMode = settings.FastMode;
            var oldRate = Engine.TimeScale;
            var frames = System.Environment.GetEnvironmentVariable("PIPPI_ACT4_FRAME_DIR");
            string action = "setup";
            int index = 0;
            double clock = 0;
            var previousFrame = Time.GetTicksUsec();
            var frameTimes = new List<double>();
            int Hits() => CombatManager.Instance.History.Entries.OfType<DamageReceivedEntry>()
                .Count(e => e.Dealer == Owner && e.Receiver.Side != Owner.Side);
            var before = Hits();
            int Draws() => CombatManager.Instance.History.Entries.OfType<CardDrawnEntry>().Count(e => e.Card.Owner == player);
            int drawn = Draws();
            var drawBeats = new HashSet<int>();
            List<double> impacts = [];
            void Tick()
            {
                ulong now = Time.GetTicksUsec();
                if (clock >= .30 && frames == null)
                {
                    var elapsed = (now - previousFrame) / 1000.0;
                    frameTimes.Add(elapsed);
                    if (elapsed > 33.34) ReportLine($"FRAME {action} at={clock:F3} ms={elapsed:F2}");
                }
                previousFrame = now;
                clock += tree.Root.GetProcessDeltaTime();
                int count = Hits();
                if (count != before)
                {
                    impacts.Add(clock);
                    before = count;
                }
                if (suite.EndsWith("-long") && drawn != Draws())
                {
                    drawn = Draws();
                    drawBeats.Add(impacts.Count);
                    ReportLine($"DRAW at {clock:F3} after hit {impacts.Count} Combo={ComboAmount}");
                }
                if (frames == null || index >= 2400) return;
                using var image = tree.Root.GetTexture().GetImage();
                image.SaveJpg(Path.Combine(frames, $"{index++:D4}.jpg"), .96f);
            }
            async Task Pause(double time) => await tree.ToSignal(tree.CreateTimer(time), SceneTreeTimer.SignalName.Timeout);
            async Task Measure<T>(bool manual = false) where T : CardModel
            {
                action = "add " + typeof(T).Name;
                var card = await Add<T>();
                action = "play " + typeof(T).Name;
                var start = Hits();
                double origin = clock;
                impacts.Clear();
                if (manual) await ManualBalance(card);
                else await Play(card);
                await Pause(.12);
                var gaps = impacts.Skip(1).Zip(impacts, (now, prev) => now - prev).ToArray();
                var name = typeof(T).Name;
                ReportLine($"MOTION {name} hits={Hits()-start} origin={origin:F3} end={clock:F3} rate={rig.GetMeta("pippi_motion_rate", 1f).AsSingle():F2} first={impacts.FirstOrDefault()-origin:F3} gaps={string.Join(",", gaps.Select(t => t.ToString("F3")))}");
                Check(name + " damage", Hits() > start ? 1 : 0, 1);
                if (!instant && typeof(T) == typeof(Mmmmmmm))
                {
                    // Both current modes have seven random single-target beats.
                    // Preserve the older build's extra volley in comparison runs.
                    bool legacyVolley = baseline && !light;
                    Check("random damage events", Hits()-start, 7 + (legacyVolley ? Combat.HittableEnemies.Count : 0));
                    Check("random waves", impacts.Count, legacyVolley ? 8 : 7);
                    if (!fast && !native)
                        Check("random hit spacing", gaps.Take(6).All(d =>
                            baseline ? d is >= .19 and < .30 : d is >= .30 and < .55) ? 1 : 0, 1);
                }
                if (typeof(T) == typeof(TheBigBlack))
                {
                    int waves = light ? 7 : 15;
                    Check("base hit count", card.DynamicVars["Hits"].IntValue, waves);
                    Check("all enemies on each beat", Hits()-start, waves * Combat.HittableEnemies.Count);
                    if (!instant)
                    {
                        Check("one contact per wave", impacts.Count, waves);
                        // A Combo draw may pause the command. Keep that native wait and measure
                        // the ordinary beats separately, without allowing an unexplained stall.
                        Check("long rhythm", gaps.Select((gap, i) =>
                            gap >= .24 && gap < (drawBeats.Contains(i+1) ? .65 : .38)).All(ok => ok) ? 1 : 0, 1);
                    }
                }
                if (typeof(T) == typeof(RepeatSlider))
                {
                    // Light starts with two waves until a prior multi-hit card has been played.
                    int waves = light ? 2 : card.DynamicVars["Hits"].IntValue;
                    Check("slider waves", Hits()-start, waves * Combat.HittableEnemies.Count);
                    if (!instant)
                    {
                        Check("one time per wave", impacts.Count, waves);
                        Check("slider speed", gaps.All(gap => fast || native || baseline
                            ? gap < .30 : gap is >= .36 and < .70) ? 1 : 0, 1);
                    }
                }
            }
            try
            {
                Engine.TimeScale = 1;
                settings.FastMode = instant ? FastModeType.Instant : native ? FastModeType.Fast : FastModeType.Normal;
                solo.SetValue(null, fast);
                tree.ProcessFrame += Tick;
                await Pause(.30);
                async Task Guard<T>() where T : CardModel
                {
                    action = typeof(T).Name;
                    int block = Owner.Block;
                    ReportLine($"GUARD {typeof(T).Name} start={clock:F3}");
                    await Play<T>();
                    Check(typeof(T).Name + " block", Owner.Block > block ? 1 : 0, 1);
                    await Pause(.38);
                }
                if (suite.EndsWith("-long"))
                {
                    await Measure<TheBigBlack>();
                    return;
                }
                await Guard<DefendPippi>();
                await Guard<PenDefense>();
                if (suite.EndsWith("-guard"))
                {
                    await Pause(.65);
                    foreach (bool wounded in new[] { false, true })
                    {
                        if (wounded)
                        {
                            await CreatureCmd.SetCurrentHp(Owner, 10);
                            await Pause(.5);
                            await Guard<DefendPippi>();
                        }
                        await Pause(.4);
                        int hp = Owner.CurrentHp, block = Owner.Block;
                        await CreatureCmd.Damage(_context, Owner, 3, ValueProp.Move, Enemy, null, null);
                        Check("full block preserves HP", Owner.CurrentHp, hp);
                        Check("absorbs hit", Owner.Block, block-3);
                        await Pause(1.25);
                    }
                    return;
                }
                await Measure<StrikePippi>(true);
                await Measure<RepeatSlider>(true);
                await Measure<FingerSwitch>(true);
                await Measure<Jump>();
                await Measure<Mmmmmmm>();
                if (!light) await Measure<YomiYori>();
                await Pause(1.2);
                Check("returns to idle", rig.Call("is_signature_casting").AsBool() ? 1 : 0, 0);
                ReportLine($"MOTION end={clock:F3} frames={index}");
                if (frameTimes.Count > 0)
                {
                    frameTimes.Sort();
                    double Percentile(double p) => frameTimes[(int)(p * (frameTimes.Count - 1))];
                    ReportLine($"FRAMES n={frameTimes.Count} median={Percentile(.5):F2} p95={Percentile(.95):F2} p99={Percentile(.99):F2} max={frameTimes[^1]:F2} over33ms={frameTimes.Count(t => t > 33.34)}");
                }
            }
            finally
            {
                tree.ProcessFrame -= Tick;
                settings.FastMode = oldMode;
                solo.SetValue(null, oldFast);
                Engine.TimeScale = oldRate;
            }
        }
    }
}
